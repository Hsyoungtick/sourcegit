using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OpenAI.Chat;

namespace SourceGit.AI
{
    public class Agent
    {
        public Agent(Service service)
        {
            _service = service;
        }

        public async Task GenerateCommitMessageAsync(string repo, string currentBranch, string changeList, string amendParent, Action<string> onUpdate, CancellationToken cancellation)
        {
            var chatClient = _service.GetOpenAIClient().GetChatClient(_service.Model);
            if (chatClient == null)
                throw new Exception("Failed to fetch available models from this service. Please check your configuration and try again.");

            var options = new ChatCompletionOptions() { Tools = { ChatTools.GetDetailChangesInFile } };
#pragma warning disable OPENAI001
            if (!_service.ReasoningEffortLevel.Equals(Options.IgnoredReasoningEffortLevel, StringComparison.OrdinalIgnoreCase))
                options.ReasoningEffortLevel = new ChatReasoningEffortLevel(_service.ReasoningEffortLevel);
#pragma warning restore OPENAI001

            var userMessageBuilder = new StringBuilder();
            userMessageBuilder
                .AppendLine("Generate a git commit subject (title only) for the given repository changes.")
                .AppendLine("- Read all given changed files before generating. Only binary files (such as images, audios ...) can be skipped.")
                .AppendLine("- Follow the rule of conventional commit message and output only the subject line, without body or bullet lists.")
                .AppendLine("- Output exactly two lines in this order: the first line in Chinese, the second line in English.")
                .AppendLine("- Do not explain your output nor introduce your answer. Do not output anything else.")
                .AppendLine(_service.AdditionalPrompt)
                .Append("Repository path: ").AppendLine(repo.Quoted())
                .Append("Current branch: ").AppendLine(currentBranch.Quoted())
                .AppendLine("Changed files ('A' means added, 'M' means modified, 'D' means deleted, 'T' means type changed, 'R' means renamed, 'C' means copied): ")
                .Append(changeList);

            var messages = new List<ChatMessage>() { new UserChatMessage(userMessageBuilder.ToString()) };

            do
            {
                ChatCompletion completion = await chatClient.CompleteChatAsync(messages, options, cancellation);
                var inProgress = false;

                switch (completion.FinishReason)
                {
                    case ChatFinishReason.Stop:
                        if (onUpdate != null)
                        {
                            onUpdate.Invoke(string.Empty);
                            onUpdate.Invoke("# 助手");
                            if (completion.Content.Count > 0)
                            {
                                var text = completion.Content[0].Text.ReplaceLineEndings("\n").Trim();
                                var start = 0;
                                var len = text.Length;
                                if (text.StartsWith("```", StringComparison.Ordinal))
                                {
                                    var idx = text.IndexOf('\n') + 1;
                                    start += idx;
                                    len -= idx;
                                }

                                if (text.EndsWith("\n```", StringComparison.Ordinal))
                                    len -= 4;

                                if (len > 0)
                                    onUpdate.Invoke(text.Substring(start, len));
                                else
                                    onUpdate.Invoke("[No content was generated.]");
                            }
                            else
                            {
                                onUpdate.Invoke("[No content was generated.]");
                            }

                            onUpdate.Invoke(string.Empty);
                            onUpdate.Invoke("# Token 用量");
                            onUpdate.Invoke($"总计：{completion.Usage.TotalTokenCount}，输入：{completion.Usage.InputTokenCount}，输出：{completion.Usage.OutputTokenCount}");
                        }
                        break;
                    case ChatFinishReason.Length:
                        throw new Exception("The response was cut off because it reached the maximum length. Consider increasing the max tokens limit.");
                    case ChatFinishReason.ToolCalls:
                        {
                            var message = new AssistantChatMessage(completion);
#pragma warning disable SCME0001
                            var hasReasoningContent = completion.Patch.TryGetValue("$.choices[0].message.reasoning_content"u8, out string reasoning);
                            if (hasReasoningContent)
                            {
                                if (string.IsNullOrEmpty(reasoning))
                                    message.Patch.Set("$.reasoning_content"u8, BinaryData.FromString("\"\""));
                                else
                                    message.Patch.Set("$.reasoning_content"u8, reasoning);
                            }
#pragma warning restore SCME0001
                            messages.Add(message);

                            foreach (var call in completion.ToolCalls)
                            {
                                var result = await ChatTools.ProcessAsync(call, repo, amendParent, onUpdate);
                                messages.Add(result);
                            }

                            inProgress = true;
                            break;
                        }
                    case ChatFinishReason.ContentFilter:
                        throw new Exception("Omitted content due to a content filter flag");
                    default:
                        break;
                }

                if (!inProgress)
                    break;
            } while (true);
        }

        private readonly Service _service;
    }
}
