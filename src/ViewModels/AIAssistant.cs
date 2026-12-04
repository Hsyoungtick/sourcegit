using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class AIAssistant : ObservableObject
    {
        public List<string> AvailableModels
        {
            get => _service.CachedAvailableModels;
        }

        public string SelectedModel
        {
            get => _selectedModel;
            set
            {
                if (SetProperty(ref _selectedModel, value))
                {
                    _service.Model = value;

                    if (!_isFetchingModels)
                    {
                        var _ = GenAsync();
                    }
                }
            }
        }

        public bool IsGenerating
        {
            get => _isGenerating;
            private set => SetProperty(ref _isGenerating, value);
        }

        public string Text
        {
            get => _text;
            private set => SetProperty(ref _text, value);
        }

        public bool HasProcessInfo => _assistantStart > 0;

        public bool IsProcessVisible
        {
            get => _isProcessVisible;
            set
            {
                if (SetProperty(ref _isProcessVisible, value))
                    UpdateText();
            }
        }

        public string ResponseEnglish
        {
            get => _responseEnglish;
            private set => SetProperty(ref _responseEnglish, value);
        }

        public string ResponseChinese
        {
            get => _responseChinese;
            private set => SetProperty(ref _responseChinese, value);
        }

        public AIAssistant(Repository repo, AI.Service service, List<Models.Change> changes)
        {
            _repo = repo;
            _service = service;
            _selectedModel = service.Model;
            _cancel = new CancellationTokenSource();

            var builder = new StringBuilder();
            foreach (var c in changes)
                SerializeChange(c, builder);
            _changeList = builder.ToString();

            if (changes.Count > 0 && changes[0].DataForAmend is { } amend)
                _amendParent = amend.ParentSHA;
        }

        public async Task GenAsync()
        {
            if (_cancel is { IsCancellationRequested: false })
                _cancel.Cancel();
            _cancel = new CancellationTokenSource();

            var builder = new StringBuilder();
            var contentLines = new List<string>();
            var foundResponse = false;
            var currentBranchName = _repo.CurrentBranch?.Name ?? "main";

            Text = string.Empty;
            ResponseEnglish = string.Empty;
            ResponseChinese = string.Empty;
            IsGenerating = true;
            _assistantStart = -1;
            _isProcessVisible = true;
            OnPropertyChanged(nameof(IsProcessVisible));
            OnPropertyChanged(nameof(HasProcessInfo));

            try
            {
                if (_service.AutoFetchAvailableModels)
                {
                    if (_service.CachedAvailableModels.Count == 0)
                    {
                        _isFetchingModels = true;
                        builder.AppendLine("正在获取可用模型...");
                        Text = builder.ToString();

                        var models = await _service.GetOpenAIClient().GetOpenAIModelClient().GetModelsAsync();
                        var availableModels = new List<string>();
                        foreach (var m in models.Value)
                            availableModels.Add(m.Id);

                        if (availableModels.Count == 0)
                            throw new Exception("未找到可用模型。请检查 OpenAI API Key 和网络连接。");

                        var lastUsedModel = _selectedModel;
                        _service.CachedAvailableModels = availableModels;
                        OnPropertyChanged(nameof(AvailableModels));

                        if (!availableModels.Contains(lastUsedModel))
                        {
                            SelectedModel = availableModels[0];
                            builder.AppendLine($"上次使用的模型（{lastUsedModel}）不可用，已自动切换为第一个可用模型。");
                            Text = builder.ToString();
                        }
                        else
                        {
                            SelectedModel = null; // Force update views.
                            SelectedModel = lastUsedModel;
                        }
                        _isFetchingModels = false;
                    }
                }
                else if (string.IsNullOrEmpty(_selectedModel))
                {
                    throw new Exception("未选择模型且未开启自动获取。请选择一个模型或开启自动获取。");
                }

                builder.AppendLine("正在请求 AI 生成提交信息...").AppendLine();
                Text = builder.ToString();

                await new AI.Agent(_service).GenerateCommitMessageAsync(_repo.FullPath, currentBranchName, _changeList, _amendParent, message =>
                {
                    builder.AppendLine(message);

                    var lines = message.ReplaceLineEndings("\n").Split('\n');
                    foreach (var raw in lines)
                    {
                        var line = raw.Trim();
                        if (!foundResponse)
                        {
                            if (line == "# 助手")
                                foundResponse = true;

                            continue;
                        }

                        if (line == "# Token 用量")
                        {
                            foundResponse = false;
                            continue;
                        }

                        if (line.Length > 0)
                            contentLines.Add(line);
                    }

                    var snapshot = builder.ToString();
                    Dispatcher.UIThread.Post(() =>
                    {
                        _rawText = snapshot;
                        UpdateText();
                    });
                }, _cancel.Token);

                ResponseChinese = contentLines.Count > 0 ? contentLines[0] : string.Empty;
                ResponseEnglish = contentLines.Count > 1 ? contentLines[1] : string.Empty;

                _rawText = builder.ToString();
                _assistantStart = _rawText.IndexOf("# 助手", StringComparison.Ordinal);
                if (_assistantStart > 0)
                {
                    OnPropertyChanged(nameof(HasProcessInfo));
                    IsProcessVisible = false;
                }
                else
                {
                    UpdateText();
                }
            }
            catch (OperationCanceledException)
            {
                // Do nothing and leave `IsGenerating` to current (may already changed), so that the UI can update accordingly.
                return;
            }
            catch (Exception e)
            {
                builder
                    .AppendLine()
                    .AppendLine("[错误]")
                    .Append(e.Message);

                Text = builder.ToString();
                ResponseEnglish = string.Empty;
                ResponseChinese = string.Empty;
            }

            IsGenerating = false;
        }

        public void Use(string text)
        {
            _repo.SetCommitMessage(text);
        }

        public void UseEnglish()
        {
            if (!string.IsNullOrEmpty(ResponseEnglish))
                Use(ResponseEnglish);
        }

        public void UseChinese()
        {
            if (!string.IsNullOrEmpty(ResponseChinese))
                Use(ResponseChinese);
        }

        public void Cancel()
        {
            _cancel?.Cancel();
        }

        private void UpdateText()
        {
            if (_isProcessVisible || _assistantStart < 0 || _assistantStart >= _rawText.Length)
                Text = _rawText;
            else
                Text = _rawText.Substring(_assistantStart);
        }

        private void SerializeChange(Models.Change c, StringBuilder builder)
        {
            var status = c.Index switch
            {
                Models.ChangeState.Added => "A",
                Models.ChangeState.Modified => "M",
                Models.ChangeState.Deleted => "D",
                Models.ChangeState.TypeChanged => "T",
                Models.ChangeState.Renamed => "R",
                Models.ChangeState.Copied => "C",
                _ => " ",
            };

            builder.Append(status).Append('\t');

            if (c.Index == Models.ChangeState.Renamed || c.Index == Models.ChangeState.Copied)
                builder.Append(c.OriginalPath).Append(" -> ").Append(c.Path).AppendLine();
            else
                builder.Append(c.Path).AppendLine();
        }

        private readonly Repository _repo = null;
        private readonly AI.Service _service = null;
        private readonly string _changeList = null;
        private readonly string _amendParent = null;
        private string _selectedModel = string.Empty;
        private bool _isFetchingModels = false;
        private CancellationTokenSource _cancel = null;
        private bool _isGenerating = false;
        private string _text = string.Empty;
        private string _rawText = string.Empty;
        private int _assistantStart = -1;
        private bool _isProcessVisible = true;
        private string _responseEnglish = string.Empty;
        private string _responseChinese = string.Empty;
    }
}
