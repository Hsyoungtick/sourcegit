using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public partial class Repository : UserControl
    {
        public static readonly DirectProperty<Repository, bool> IsCommitSearchPanelVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsCommitSearchPanelVisible),
                static o => o.IsCommitSearchPanelVisible,
                static (o, v) => o.IsCommitSearchPanelVisible = v);

        public bool IsCommitSearchPanelVisible
        {
            get => _isCommitSearchPanelVisible;
            set
            {
                if (SetAndRaise(IsCommitSearchPanelVisibleProperty, ref _isCommitSearchPanelVisible, value))
                    CalculateSidebarWidth();
            }
        }

        public static readonly DirectProperty<Repository, bool> IsInfoSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsInfoSidebarVisible),
                static o => o.IsInfoSidebarVisible,
                static (o, v) => o.IsInfoSidebarVisible = v);

        public bool IsInfoSidebarVisible
        {
            get => _isInfoSidebarVisible;
            set => SetAndRaise(IsInfoSidebarVisibleProperty, ref _isInfoSidebarVisible, value);
        }

        public static readonly DirectProperty<Repository, bool> IsFileSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsFileSidebarVisible),
                static o => o.IsFileSidebarVisible,
                static (o, v) => o.IsFileSidebarVisible = v);

        public bool IsFileSidebarVisible
        {
            get => _isFileSidebarVisible;
            set
            {
                if (SetAndRaise(IsFileSidebarVisibleProperty, ref _isFileSidebarVisible, value))
                    UpdateLeftSidebarLayout();
            }
        }

        public static readonly DirectProperty<Repository, bool> IsChangesSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsChangesSidebarVisible),
                static o => o.IsChangesSidebarVisible,
                static (o, v) => o.IsChangesSidebarVisible = v);

        public bool IsChangesSidebarVisible
        {
            get => _isChangesSidebarVisible;
            set => SetAndRaise(IsChangesSidebarVisibleProperty, ref _isChangesSidebarVisible, value);
        }

        public static readonly DirectProperty<Repository, bool> IsGitSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsGitSidebarVisible),
                static o => o.IsGitSidebarVisible,
                static (o, v) => o.IsGitSidebarVisible = v);

        public bool IsGitSidebarVisible
        {
            get => _isGitSidebarVisible;
            set => SetAndRaise(IsGitSidebarVisibleProperty, ref _isGitSidebarVisible, value);
        }

        public static readonly DirectProperty<Repository, bool> IsNormalSidebarVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsNormalSidebarVisible),
                static o => o.IsNormalSidebarVisible,
                static (o, v) => o.IsNormalSidebarVisible = v);

        public bool IsNormalSidebarVisible
        {
            get => _isNormalSidebarVisible;
            set
            {
                if (SetAndRaise(IsNormalSidebarVisibleProperty, ref _isNormalSidebarVisible, value))
                {
                    CalculateSidebarWidth();
                    if (value)
                        UpdateLeftSidebarLayout();
                }
            }
        }

        public static readonly DirectProperty<Repository, double> SidebarMinWidthProperty =
            AvaloniaProperty.RegisterDirect<Repository, double>(
                nameof(SidebarMinWidth),
                static o => o.SidebarMinWidth,
                static (o, v) => o.SidebarMinWidth = v);

        public double SidebarMinWidth
        {
            get => _sidebarMinWidth;
            set => SetAndRaise(SidebarMinWidthProperty, ref _sidebarMinWidth, value);
        }

        public static readonly DirectProperty<Repository, GridLength> SidebarWidthProperty =
            AvaloniaProperty.RegisterDirect<Repository, GridLength>(
                nameof(SidebarWidth),
                static o => o.SidebarWidth,
                static (o, v) => o.SidebarWidth = v);

        public GridLength SidebarWidth
        {
            get => _sidebarWidth;
            set
            {
                if (SetAndRaise(SidebarWidthProperty, ref _sidebarWidth, value))
                {
                    if (_isSidebarCollapsed)
                        return;

                    var layout = ViewModels.Preferences.Instance.Layout;
                    if (_isCommitSearchPanelVisible)
                        layout.RepositorySearchCommitWidth = value.Value;
                    else if (_isNormalSidebarVisible)
                        layout.RepositorySidebarWidth = value.Value;
                }
            }
        }

        public Repository()
        {
            _sidebarWidth = new GridLength(ViewModels.Preferences.Instance.Layout.RepositorySidebarWidth);
            InitializeComponent();
            DataContextChanged += (_, _) => SubscribeToRepository();
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);

            SubscribeToRepository();
            UpdateLeftSidebarLayout();
        }

        private void SubscribeToRepository()
        {
            if (DataContext is not ViewModels.Repository repo || repo == _subscribedRepo)
                return;

            DetachSubscriptions();
            _subscribedRepo = repo;
            _subscribedRepo.Histories.PropertyChanged += OnHistoriesPropertyChanged;
            AttachDetailSubscription(repo.Histories.DetailContext);
        }

        private void DetachSubscriptions()
        {
            if (_subscribedRepo != null)
                _subscribedRepo.Histories.PropertyChanged -= OnHistoriesPropertyChanged;

            if (_subscribedDetail != null)
                _subscribedDetail.PropertyChanged -= OnDetailPropertyChanged;

            _subscribedRepo = null;
            _subscribedDetail = null;
        }

        private void AttachDetailSubscription(object context)
        {
            if (_subscribedDetail != null)
                _subscribedDetail.PropertyChanged -= OnDetailPropertyChanged;

            _subscribedDetail = context as ViewModels.CommitDetail;
            if (_subscribedDetail != null)
                _subscribedDetail.PropertyChanged += OnDetailPropertyChanged;
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            DetachSubscriptions();
            base.OnUnloaded(e);
        }

        private void OnHistoriesPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ViewModels.Histories.DetailContext))
                return;

            AttachDetailSubscription(_subscribedRepo?.Histories.DetailContext);
            if (_subscribedRepo?.Histories.DetailContext is ViewModels.CommitDetail)
                SwitchSidebarMode(false, false, false, true);
        }

        private void OnDetailPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModels.CommitDetail.Commit) && sender is ViewModels.CommitDetail)
                SwitchSidebarMode(false, false, false, true);
        }

        private async void OnOpenConfigure(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
            {
                await this.ShowDialogAsync(new ViewModels.RepositoryConfigure(repo));
                e.Handled = true;
            }
        }

        private async void OnSkipInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.SkipMergeAsync();

            e.Handled = true;
        }

        private void OnResolveInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                repo.SelectedViewIndex = 1;

            e.Handled = true;
        }

        private async void OnAbortInProgress(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.AbortMergeAsync();

            e.Handled = true;
        }

        private void OnToggleSidebarFilter(object _, RoutedEventArgs e)
        {
            FilterBox.Focus();
            e.Handled = true;
        }

        private void OnPinnedBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            LocalBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnLocalBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnRemoteBranchTreeSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            LocalBranchTree.UnselectAll();
            TagsList.UnselectAll();
        }

        private void OnTagsSelectionChanged(object _1, RoutedEventArgs _2)
        {
            PinnedBranchTree.UnselectAll();
            LocalBranchTree.UnselectAll();
            RemoteBranchTree.UnselectAll();
        }

        private void OnWorktreeContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.Worktree worktree } ctrl && DataContext is ViewModels.Repository repo)
            {
                var menu = new ContextMenu();

                var switchTo = new MenuItem();
                switchTo.Header = App.Text("Worktree.Open");
                switchTo.Icon = this.CreateMenuIcon("Icons.Folder.Open");
                switchTo.Click += (_, ev) =>
                {
                    repo.OpenWorktree(worktree);
                    ev.Handled = true;
                };
                menu.Items.Add(switchTo);
                menu.Items.Add(new MenuItem() { Header = "-" });

                if (worktree.IsLocked)
                {
                    var unlock = new MenuItem();
                    unlock.Header = App.Text("Worktree.Unlock");
                    unlock.Icon = this.CreateMenuIcon("Icons.Unlock");
                    unlock.Click += async (_, ev) =>
                    {
                        await repo.UnlockWorktreeAsync(worktree);
                        ev.Handled = true;
                    };
                    menu.Items.Add(unlock);
                }
                else
                {
                    var loc = new MenuItem();
                    loc.Header = App.Text("Worktree.Lock");
                    loc.Icon = this.CreateMenuIcon("Icons.Lock");
                    loc.IsEnabled = !worktree.IsMain;
                    loc.Click += async (_, ev) =>
                    {
                        await repo.LockWorktreeAsync(worktree);
                        ev.Handled = true;
                    };
                    menu.Items.Add(loc);
                }

                var remove = new MenuItem();
                remove.Header = App.Text("Worktree.Remove");
                remove.Icon = this.CreateMenuIcon("Icons.Clear");
                remove.IsEnabled = !worktree.IsCurrent && !worktree.IsMain;
                remove.Click += (_, ev) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.RemoveWorktree(repo, worktree));
                    ev.Handled = true;
                };
                menu.Items.Add(remove);

                var copy = new MenuItem();
                copy.Header = App.Text("Worktree.CopyPath");
                copy.Icon = this.CreateMenuIcon("Icons.Copy");
                copy.Click += async (_, ev) =>
                {
                    await this.CopyTextAsync(worktree.FullPath);
                    ev.Handled = true;
                };
                menu.Items.Add(new MenuItem() { Header = "-" });
                menu.Items.Add(copy);
                menu.Open(ctrl);
            }

            e.Handled = true;
        }

        private void OnWorktreeDoubleTapped(object sender, TappedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.Worktree worktree } && DataContext is ViewModels.Repository repo)
                repo.OpenWorktree(worktree);

            e.Handled = true;
        }

        private void OnWorktreeListPropertyChanged(object _, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ItemsControl.ItemsSourceProperty || e.Property == IsVisibleProperty)
                UpdateLeftSidebarLayout();
        }

        private void OnSwitchToChangesSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(true, false, false, false);
        }

        private void OnSwitchToGitSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(false, false, true, false);
        }

        private void OnSwitchToFileSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(false, true, false, false);
        }

        private void OnSwitchToInfoSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(false, false, false, true);
        }

        private void OnSwitchToStashes(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
            {
                repo.SelectedViewIndex = 2;

                IsChangesSidebarVisible = false;
                IsFileSidebarVisible = false;
                IsGitSidebarVisible = false;
                IsInfoSidebarVisible = false;

                BtnChangesSidebar.IsChecked = false;
                BtnFileSidebar.IsChecked = false;
                BtnGitSidebar.IsChecked = false;
                BtnInfoSidebar.IsChecked = false;
            }

            e.Handled = true;
        }

        private void SwitchSidebarMode(bool changes, bool files, bool git, bool info)
        {
            if (DataContext is ViewModels.Repository repo && repo.SelectedViewIndex != 0)
                repo.SelectedViewIndex = 0;

            IsChangesSidebarVisible = changes;
            IsFileSidebarVisible = files;
            IsGitSidebarVisible = git;
            IsInfoSidebarVisible = info;

            BtnChangesSidebar.IsChecked = changes;
            BtnFileSidebar.IsChecked = files;
            BtnGitSidebar.IsChecked = git;
            BtnInfoSidebar.IsChecked = info;

            SidebarToolbar.Height = info ? 0 : 32;
            SidebarToolbar.Opacity = info ? 0 : 1;
            SidebarToolbar.IsHitTestVisible = !info;

            HideFileContentPane();
        }

        private async void OnCommitFromSidebar(object _, RoutedEventArgs e)
        {
            if (App.GetLauncher() is { CommandPalette: { } })
                return;

            if (DataContext is ViewModels.Repository repo)
                await repo.WorkingCopy.CommitAsync(false, false);

            e.Handled = true;
        }

        private async void OnSidebarStageSelected(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedUnstaged: { Count: > 0 } selection } wc })
            {
                var next = SidebarUnstagedChangesView.GetNextChangeWithoutSelection();
                await wc.StageChangesAsync(selection.Changes, next);
                SidebarUnstagedChangesView.TakeFocus();
            }

            e.Handled = true;
        }

        private async void OnSidebarStageAll(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { } wc })
                await wc.StageChangesAsync(wc.VisibleUnstaged, null);

            e.Handled = true;
        }

        private async void OnSidebarUnstageSelected(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedStaged: { Count: > 0 } selection } wc })
            {
                var next = SidebarStagedChangesView.GetNextChangeWithoutSelection();
                await wc.UnstageChangesAsync(selection.Changes, next);
                SidebarStagedChangesView.TakeFocus();
            }

            e.Handled = true;
        }

        private async void OnSidebarUnstageAll(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { } wc })
                await wc.UnstageChangesAsync(wc.VisibleStaged, null);

            e.Handled = true;
        }

        private void OnSidebarUnstagedContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedUnstaged: { Count: > 0 } selection } wc } repo &&
                sender is Control ctl)
            {
                var menu = new ContextMenu();
                var changes = selection.Changes;
                var single = changes.Count == 1 && !selection.HasFolder ? changes[0] : null;

                if (single != null)
                {
                    var fullPath = Native.OS.GetAbsPath(repo.FullPath, single.Path);
                    TryAddOpenFileItem(menu, fullPath);

                    var diff = new MenuItem()
                    {
                        Header = App.Text("OpenInExternalMergeTool"),
                        Icon = this.CreateMenuIcon("Icons.OpenWith"),
                        Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+D" : "Ctrl+Shift+D",
                    };
                    diff.Click += (_, ev) =>
                    {
                        wc.UseExternalDiffTool(single, true);
                        ev.Handled = true;
                    };
                    menu.Items.Add(diff);

                    var explore = new MenuItem()
                    {
                        Header = App.Text("RevealFile"),
                        Icon = this.CreateMenuIcon("Icons.Explore"),
                        IsEnabled = Path.Exists(fullPath),
                    };
                    explore.Click += (_, ev) =>
                    {
                        Native.OS.OpenInFileManager(fullPath);
                        ev.Handled = true;
                    };
                    menu.Items.Add(explore);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    var stage = new MenuItem()
                    {
                        Header = App.Text("FileCM.Stage"),
                        Icon = this.CreateMenuIcon("Icons.File.Add"),
                        Tag = "Enter/Space",
                    };
                    stage.Click += async (_, ev) =>
                    {
                        await wc.StageChangesAsync(changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(stage);

                    var discard = new MenuItem()
                    {
                        Header = App.Text("FileCM.Discard"),
                        Icon = this.CreateMenuIcon("Icons.Undo"),
                        Tag = "Back/Delete",
                    };
                    discard.Click += (_, ev) =>
                    {
                        wc.Discard(changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(discard);

                    var stash = new MenuItem()
                    {
                        Header = App.Text("FileCM.Stash"),
                        Icon = this.CreateMenuIcon("Icons.Stashes.Add"),
                    };
                    stash.Click += (_, ev) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.StashChanges(repo, changes));
                        ev.Handled = true;
                    };
                    menu.Items.Add(stash);

                    var patch = new MenuItem()
                    {
                        Header = App.Text("FileCM.SaveAsPatch"),
                        Icon = this.CreateMenuIcon("Icons.Save"),
                    };
                    patch.Click += async (_, ev) => await SaveChangesToPatchAsync(repo, wc, changes, ev);
                    menu.Items.Add(patch);

                    var assume = new MenuItem()
                    {
                        Header = App.Text("FileCM.AssumeUnchanged"),
                        Icon = this.CreateMenuIcon("Icons.File.Ignore"),
                        IsVisible = single.WorkTree != Models.ChangeState.Untracked,
                    };
                    assume.Click += async (_, ev) =>
                    {
                        var log = repo.CreateLog("Assume File Unchanged");
                        await new Commands.AssumeUnchanged(repo.FullPath, single.Path, true).Use(log).ExecAsync();
                        log.Complete();
                        ev.Handled = true;
                    };
                    menu.Items.Add(assume);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    AddHistoryAndBlame(menu, repo, single);
                    AddCopyItems(menu, repo, single.Path, fullPath);
                }
                else
                {
                    var stage = new MenuItem() { Header = App.Text("FileCM.StageMulti", changes.Count) };
                    stage.Click += async (_, ev) =>
                    {
                        await wc.StageChangesAsync(changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(stage);

                    var stageAll = new MenuItem() { Header = App.Text("WorkingCopy.Unstaged.StageAll") };
                    stageAll.Click += async (_, ev) =>
                    {
                        await wc.StageChangesAsync(wc.VisibleUnstaged, null);
                        ev.Handled = true;
                    };
                    menu.Items.Add(stageAll);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    var discard = new MenuItem() { Header = App.Text("FileCM.DiscardMulti", changes.Count) };
                    discard.Click += (_, ev) =>
                    {
                        wc.Discard(changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(discard);

                    var stash = new MenuItem() { Header = App.Text("FileCM.StashMulti", changes.Count) };
                    stash.Click += (_, ev) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.StashChanges(repo, changes));
                        ev.Handled = true;
                    };
                    menu.Items.Add(stash);
                }

                menu.Open(ctl);
                e.Handled = true;
            }
        }

        private void OnSidebarStagedContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedStaged: { Count: > 0 } selection } wc } repo &&
                sender is Control ctl)
            {
                var menu = new ContextMenu();
                var changes = selection.Changes;
                var single = changes.Count == 1 && !selection.HasFolder ? changes[0] : null;

                if (single != null)
                {
                    var fullPath = Native.OS.GetAbsPath(repo.FullPath, single.Path);
                    TryAddOpenFileItem(menu, fullPath);

                    var explore = new MenuItem()
                    {
                        Header = App.Text("RevealFile"),
                        Icon = this.CreateMenuIcon("Icons.Explore"),
                        IsEnabled = Path.Exists(fullPath),
                    };
                    explore.Click += (_, ev) =>
                    {
                        Native.OS.OpenInFileManager(fullPath);
                        ev.Handled = true;
                    };
                    menu.Items.Add(explore);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    var unstage = new MenuItem()
                    {
                        Header = App.Text("FileCM.Unstage"),
                        Icon = this.CreateMenuIcon("Icons.File.Remove"),
                        Tag = "Enter/Space",
                    };
                    unstage.Click += async (_, ev) =>
                    {
                        await wc.UnstageChangesAsync(changes, SidebarStagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(unstage);

                    var unstageAll = new MenuItem() { Header = App.Text("WorkingCopy.Staged.UnstageAll") };
                    unstageAll.Click += async (_, ev) =>
                    {
                        await wc.UnstageChangesAsync(wc.VisibleStaged, null);
                        ev.Handled = true;
                    };
                    menu.Items.Add(unstageAll);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    AddHistoryAndBlame(menu, repo, single);
                    AddCopyItems(menu, repo, single.Path, fullPath);
                }
                else
                {
                    var unstage = new MenuItem() { Header = App.Text("FileCM.UnstageMulti", changes.Count) };
                    unstage.Click += async (_, ev) =>
                    {
                        await wc.UnstageChangesAsync(changes, SidebarStagedChangesView.GetNextChangeWithoutSelection());
                        ev.Handled = true;
                    };
                    menu.Items.Add(unstage);

                    var unstageAll = new MenuItem() { Header = App.Text("WorkingCopy.Staged.UnstageAll") };
                    unstageAll.Click += async (_, ev) =>
                    {
                        await wc.UnstageChangesAsync(wc.VisibleStaged, null);
                        ev.Handled = true;
                    };
                    menu.Items.Add(unstageAll);
                }

                menu.Open(ctl);
                e.Handled = true;
            }
        }

        private void OnWorkingCopyFileRowContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is not ViewModels.Repository repo ||
                sender is not Grid { DataContext: ViewModels.WorkingCopyFileRow row } grid)
                return;

            var menu = new ContextMenu();
            if (row.IsFolder)
            {
                var explore = new MenuItem()
                {
                    Header = App.Text("RevealFile"),
                    Icon = this.CreateMenuIcon("Icons.Explore"),
                    IsEnabled = Directory.Exists(row.FullPath),
                };
                explore.Click += (_, ev) =>
                {
                    Native.OS.OpenInFileManager(row.FullPath);
                    ev.Handled = true;
                };
                menu.Items.Add(explore);

                var history = new MenuItem()
                {
                    Header = App.Text("DirHistories"),
                    Icon = this.CreateMenuIcon("Icons.Histories"),
                };
                history.Click += (_, ev) =>
                {
                    this.ShowWindow(new ViewModels.DirHistories(repo, row.Path));
                    ev.Handled = true;
                };
                menu.Items.Add(history);
                menu.Items.Add(new MenuItem() { Header = "-" });

                var collapse = new MenuItem() { Header = "全部折叠" };
                collapse.Click += (_, ev) =>
                {
                    repo.CollapseAllWorkingCopyFileRows();
                    ev.Handled = true;
                };
                menu.Items.Add(collapse);
            }
            else
            {
                TryAddOpenFileItem(menu, row.FullPath);

                var explore = new MenuItem()
                {
                    Header = App.Text("RevealFile"),
                    Icon = this.CreateMenuIcon("Icons.Explore"),
                    IsEnabled = System.IO.File.Exists(row.FullPath),
                };
                explore.Click += (_, ev) =>
                {
                    Native.OS.OpenInFileManager(row.FullPath);
                    ev.Handled = true;
                };
                menu.Items.Add(explore);
                menu.Items.Add(new MenuItem() { Header = "-" });

                AddHistoryAndBlame(menu, repo, row.Path);
                AddCopyItems(menu, repo, row.Path, row.FullPath);
            }

            menu.Open(grid);
            e.Handled = true;
        }

        private void TryAddOpenFileItem(ContextMenu menu, string fullpath)
        {
            var openWith = new MenuItem()
            {
                Header = App.Text("Open"),
                Icon = this.CreateMenuIcon("Icons.OpenWith"),
                IsEnabled = System.IO.File.Exists(fullpath),
            };

            if (openWith.IsEnabled)
            {
                var defaultEditor = new MenuItem()
                {
                    Header = App.Text("Open.SystemDefaultEditor"),
                    Tag = OperatingSystem.IsMacOS() ? "⌘+O" : "Ctrl+O",
                };
                defaultEditor.Click += (_, ev) =>
                {
                    Native.OS.OpenWithDefaultEditor(fullpath);
                    ev.Handled = true;
                };
                openWith.Items.Add(defaultEditor);

                var tools = Native.OS.ExternalTools;
                if (tools.Count > 0)
                {
                    openWith.Items.Add(new MenuItem() { Header = "-" });
                    foreach (var tool in tools)
                    {
                        var item = new MenuItem()
                        {
                            Header = tool.Name,
                            Icon = new Image { Width = 16, Height = 16, Source = tool.IconImage },
                        };
                        item.Click += (_, ev) =>
                        {
                            tool.Launch(fullpath.Quoted());
                            ev.Handled = true;
                        };
                        openWith.Items.Add(item);
                    }
                }
            }

            menu.Items.Add(openWith);
        }

        private void AddHistoryAndBlame(ContextMenu menu, ViewModels.Repository repo, Models.Change change)
        {
            if (change != null)
                AddHistoryAndBlame(menu, repo, change.Path);
        }

        private void AddHistoryAndBlame(ContextMenu menu, ViewModels.Repository repo, string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            var history = new MenuItem()
            {
                Header = App.Text("FileHistory"),
                Icon = this.CreateMenuIcon("Icons.Histories"),
            };
            history.Click += (_, ev) =>
            {
                this.ShowWindow(new ViewModels.FileHistories(repo.FullPath, path));
                ev.Handled = true;
            };
            menu.Items.Add(history);

            var blame = new MenuItem()
            {
                Header = App.Text("Blame") + " (HEAD-only)",
                Icon = this.CreateMenuIcon("Icons.Blame"),
            };
            blame.Click += async (_, ev) =>
            {
                var commit = await new Commands.QuerySingleCommit(repo.FullPath, "HEAD").GetResultAsync();
                this.ShowWindow(new ViewModels.Blame(repo.FullPath, path, commit));
                ev.Handled = true;
            };
            menu.Items.Add(blame);
            menu.Items.Add(new MenuItem() { Header = "-" });
        }

        private void AddCopyItems(ContextMenu menu, ViewModels.Repository repo, string path, string fullPath)
        {
            var copy = new MenuItem()
            {
                Header = App.Text("CopyPath"),
                Icon = this.CreateMenuIcon("Icons.Copy"),
                Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C",
            };
            copy.Click += async (_, ev) =>
            {
                await this.CopyTextAsync(path);
                ev.Handled = true;
            };
            menu.Items.Add(copy);

            var copyFull = new MenuItem()
            {
                Header = App.Text("CopyFullPath"),
                Icon = this.CreateMenuIcon("Icons.Copy"),
                Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+C" : "Ctrl+Shift+C",
            };
            copyFull.Click += async (_, ev) =>
            {
                await this.CopyTextAsync(fullPath);
                ev.Handled = true;
            };
            menu.Items.Add(copyFull);
        }

        private async System.Threading.Tasks.Task SaveChangesToPatchAsync(
            ViewModels.Repository repo,
            ViewModels.WorkingCopy wc,
            List<Models.Change> changes,
            RoutedEventArgs e)
        {
            var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (storageProvider == null)
                return;

            var options = new FilePickerSaveOptions();
            options.Title = App.Text("FileCM.SaveAsPatch");
            options.DefaultExtension = ".patch";
            options.FileTypeChoices = [new FilePickerFileType("Patch File") { Patterns = ["*.patch"] }];

            try
            {
                var storageFile = await storageProvider.SaveFilePickerAsync(options);
                if (storageFile != null)
                    await wc.SaveChangesToPatchAsync(changes, true, storageFile.Path.LocalPath);
            }
            catch (Exception exception)
            {
                repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
            }

            e.Handled = true;
        }

        private async void OnSidebarUnstagedChangeDoubleTapped(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedUnstaged: { Count: > 0 } selection } wc })
            {
                var next = SidebarUnstagedChangesView.GetNextChangeWithoutSelection();
                await wc.StageChangesAsync(selection.Changes, next);
                SidebarUnstagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnSidebarStagedChangeDoubleTapped(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedStaged: { Count: > 0 } selection } wc })
            {
                var next = SidebarStagedChangesView.GetNextChangeWithoutSelection();
                await wc.UnstageChangesAsync(selection.Changes, next);
                SidebarStagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnSidebarUnstagedKeyDown(object _, KeyEventArgs e)
        {
            if (DataContext is not ViewModels.Repository { WorkingCopy: { SelectedUnstaged: { Count: > 0 } selection } wc })
                return;

            if (e.Key is Key.Space or Key.Enter)
            {
                var next = SidebarUnstagedChangesView.GetNextChangeWithoutSelection();
                await wc.StageChangesAsync(selection.Changes, next);
                SidebarUnstagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnSidebarStagedKeyDown(object _, KeyEventArgs e)
        {
            if (DataContext is not ViewModels.Repository { WorkingCopy: { SelectedStaged: { Count: > 0 } selection } wc })
                return;

            if (e.Key is Key.Space or Key.Enter)
            {
                var next = SidebarStagedChangesView.GetNextChangeWithoutSelection();
                await wc.UnstageChangesAsync(selection.Changes, next);
                SidebarStagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnWorkingCopyFileRowPressed(object sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
                sender is not Control { DataContext: ViewModels.WorkingCopyFileRow row } ||
                DataContext is not ViewModels.Repository repo)
                return;

            if (row.IsFolder)
            {
                if (e.Source is not Visual visual || visual.FindAncestorOfType<ToggleButton>() == null)
                    repo.ToggleWorkingCopyFileRow(row);

                e.Handled = true;
            }
            else
            {
                await repo.ViewWorkingCopyFileAsync(row.Path);
                if (repo.WorkingCopyFileContent != null)
                    repo.ShowWorkingCopyFilePreview(row.Path);
            }
        }

        private void OnWorkingCopyFileExpanderClick(object sender, RoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.WorkingCopyFileRow { IsFolder: true } row } &&
                DataContext is ViewModels.Repository repo)
                repo.ToggleWorkingCopyFileRow(row);

            e.Handled = true;
        }

        private void OnSidebarChangesPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton != MouseButton.Left ||
                DataContext is not ViewModels.Repository repo)
                return;

            var selection = ReferenceEquals(sender, SidebarStagedChangesView)
                ? repo.WorkingCopy.SelectedStaged
                : repo.WorkingCopy.SelectedUnstaged;

            var change = selection?.Changes.FirstOrDefault();
            if (change == null || selection.HasFolder)
                return;

            repo.ShowWorkingCopyDiffPreview(change.Path);
        }

        private async void OnWorkingCopyFileSearchResultTapped(object sender, TappedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.WorkingCopyFileSearchResult result } &&
                DataContext is ViewModels.Repository repo)
            {
                await repo.ViewWorkingCopyFileAsync(result.Path);
                if (repo.WorkingCopyFileContent != null)
                    ShowFileContentPane();
            }

            e.Handled = true;
        }

        private void OnCollapseAllSidebar(object _, RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.Repository repo)
                return;

            if (_isFileSidebarVisible && repo.IsDashboardVisible)
            {
                repo.CollapseAllWorkingCopyFileRows();
                return;
            }

            repo.IsPinnedBranchGroupExpanded = false;
            repo.IsLocalBranchGroupExpanded = false;
            repo.IsRemoteGroupExpanded = false;
            repo.IsTagGroupExpanded = false;
            repo.IsSubmoduleGroupExpanded = false;
            repo.IsWorktreeGroupExpanded = false;
        }



        private void OnCloseFileContentPane(object _, RoutedEventArgs e)
        {
            HideFileContentPane();
            e.Handled = true;
        }

        private void OnSidebarSplitterDrag(object _, VectorEventArgs e)
        {
            var current = SidebarWidth.GridUnitType == GridUnitType.Pixel ? SidebarWidth.Value : SidebarMinWidth;
            var next = Math.Max(SidebarMinWidth, current + e.Vector.X);
            SidebarWidth = new GridLength(next, GridUnitType.Pixel);
        }

        private void ShowFileContentPane()
        {
            if (DataContext is ViewModels.Repository repo)
                repo.ShowWorkingCopyFilePreview(repo.WorkingCopyFilePath);
        }

        private void HideFileContentPane()
        {
            if (DataContext is ViewModels.Repository repo)
                repo.HideMainPreview();
        }

        public void ClosePreview()
        {
            HideFileContentPane();
        }

        private void OnLeftSidebarRowsChanged(object _, RoutedEventArgs e)
        {
            UpdateLeftSidebarLayout();
            e.Handled = true;
        }

        private void OnLeftSidebarSizeChanged(object _, SizeChangedEventArgs e)
        {
            if (e.HeightChanged)
                UpdateLeftSidebarLayout();
        }

        private void UpdateLeftSidebarLayout()
        {
            if (!IsLoaded || _isCommitSearchPanelVisible)
                return;

            if (DataContext is not ViewModels.Repository { UIStates: { } } vm)
                return;

            if (vm.IsDashboardVisible && _isFileSidebarVisible)
                return;

            var groupHeaders = 5 + (vm.HasPinnedBranches ? 1 : 0);
            var leftHeight = LeftSidebarGroups.Bounds.Height - 28.0 * groupHeaders - 4;
            if (leftHeight <= 0)
                return;

            var localBranchRows = vm.IsLocalBranchGroupExpanded ? LocalBranchTree.Rows.Count : 0;
            var remoteBranchRows = vm.IsRemoteGroupExpanded ? RemoteBranchTree.Rows.Count : 0;
            var desiredBranches = (localBranchRows + remoteBranchRows) * 24.0;
            var desiredPinned = (vm.HasPinnedBranches && vm.IsPinnedBranchGroupExpanded) ? 24.0 * PinnedBranchTree.Rows.Count : 0;
            var desiredTag = vm.IsTagGroupExpanded ? 24.0 * TagsList.Rows : 0;
            var desiredSubmodule = vm.IsSubmoduleGroupExpanded ? 24.0 * SubmoduleList.Rows : 0;
            var desiredWorktree = vm.IsWorktreeGroupExpanded ? 24.0 * vm.Worktrees.Count : 0;
            var desiredOthers = desiredPinned + desiredTag + desiredSubmodule + desiredWorktree;
            var hasOverflow = (desiredBranches + desiredOthers > leftHeight);

            if (vm.HasPinnedBranches && vm.IsPinnedBranchGroupExpanded)
            {
                var height = desiredPinned;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag - desiredSubmodule - desiredWorktree;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Min(desiredPinned, Math.Max(120, test));
                }

                leftHeight -= height;
                PinnedBranchTree.Height = height;
                hasOverflow = (desiredBranches + desiredTag + desiredSubmodule + desiredWorktree) > leftHeight;
            }
            else
            {
                PinnedBranchTree.Height = 0;
            }

            if (vm.IsWorktreeGroupExpanded)
            {
                var height = desiredWorktree;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag - desiredSubmodule;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                WorktreeList.Height = height;
                hasOverflow = (desiredBranches + desiredTag + desiredSubmodule) > leftHeight;
            }

            if (vm.IsSubmoduleGroupExpanded)
            {
                var height = desiredSubmodule;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches - desiredTag;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                SubmoduleList.Height = height;
                hasOverflow = (desiredBranches + desiredTag) > leftHeight;
            }

            if (vm.IsTagGroupExpanded)
            {
                var height = desiredTag;
                if (hasOverflow)
                {
                    var test = leftHeight - desiredBranches;
                    if (test < 0)
                        height = Math.Min(120, height);
                    else
                        height = Math.Max(120, test);
                }

                leftHeight -= height;
                TagsList.Height = height;
            }

            if (leftHeight > 0 && desiredBranches > leftHeight)
            {
                var local = localBranchRows * 24.0;
                var remote = remoteBranchRows * 24.0;
                var half = leftHeight / 2;
                if (vm.IsLocalBranchGroupExpanded)
                {
                    if (vm.IsRemoteGroupExpanded)
                    {
                        if (local < half)
                        {
                            LocalBranchTree.Height = local;
                            RemoteBranchTree.Height = leftHeight - local;
                        }
                        else if (remote < half)
                        {
                            RemoteBranchTree.Height = remote;
                            LocalBranchTree.Height = leftHeight - remote;
                        }
                        else
                        {
                            LocalBranchTree.Height = half;
                            RemoteBranchTree.Height = half;
                        }
                    }
                    else
                    {
                        LocalBranchTree.Height = leftHeight;
                    }
                }
                else if (vm.IsRemoteGroupExpanded)
                {
                    RemoteBranchTree.Height = leftHeight;
                }
            }
            else
            {
                if (vm.IsLocalBranchGroupExpanded)
                {
                    var height = localBranchRows * 24;
                    LocalBranchTree.Height = height;
                }

                if (vm.IsRemoteGroupExpanded)
                {
                    var height = remoteBranchRows * 24;
                    RemoteBranchTree.Height = height;
                }
            }
        }

        private void OnOpenSortLocalBranchMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingLocalBranchByName;
                var byNameAsc = new MenuItem();
                byNameAsc.Header = App.Text("Repository.BranchSort.ByName");
                if (isSortByName)
                    byNameAsc.Icon = this.CreateMenuIcon("Icons.Check");
                byNameAsc.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingLocalBranchByName = true;
                    ev.Handled = true;
                };

                var byCommitterDate = new MenuItem();
                byCommitterDate.Header = App.Text("Repository.BranchSort.ByCommitterDate");
                if (!isSortByName)
                    byCommitterDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCommitterDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingLocalBranchByName = false;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byNameAsc);
                menu.Items.Add(byCommitterDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private void OnOpenSortRemoteBranchMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingRemoteBranchByName;
                var byNameAsc = new MenuItem();
                byNameAsc.Header = App.Text("Repository.BranchSort.ByName");
                if (isSortByName)
                    byNameAsc.Icon = this.CreateMenuIcon("Icons.Check");
                byNameAsc.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingRemoteBranchByName = true;
                    ev.Handled = true;
                };

                var byCommitterDate = new MenuItem();
                byCommitterDate.Header = App.Text("Repository.BranchSort.ByCommitterDate");
                if (!isSortByName)
                    byCommitterDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCommitterDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingRemoteBranchByName = false;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byNameAsc);
                menu.Items.Add(byCommitterDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private void OnOpenSortTagMenu(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && DataContext is ViewModels.Repository repo)
            {
                var isSortByName = repo.IsSortingTagsByName;
                var byCreatorDate = new MenuItem();
                byCreatorDate.Header = App.Text("Repository.Tags.OrderByCreatorDate");
                if (!isSortByName)
                    byCreatorDate.Icon = this.CreateMenuIcon("Icons.Check");
                byCreatorDate.Click += (_, ev) =>
                {
                    if (isSortByName)
                        repo.IsSortingTagsByName = false;
                    ev.Handled = true;
                };

                var byName = new MenuItem();
                byName.Header = App.Text("Repository.Tags.OrderByName");
                if (isSortByName)
                    byName.Icon = this.CreateMenuIcon("Icons.Check");
                byName.Click += (_, ev) =>
                {
                    if (!isSortByName)
                        repo.IsSortingTagsByName = true;
                    ev.Handled = true;
                };

                var menu = new ContextMenu();
                menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
                menu.Items.Add(byName);
                menu.Items.Add(byCreatorDate);
                menu.Open(button);
            }

            e.Handled = true;
        }

        private async void OnPruneWorktrees(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo)
                await repo.PruneWorktreesAsync();

            e.Handled = true;
        }

        private void OnRemoveSelectedHistoryFilter(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Repository repo && sender is Button { DataContext: Models.HistoryFilter filter })
                repo.RemoveHistoryFilter(filter);

            e.Handled = true;
        }

        private async void OnBisectCommand(object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                DataContext is ViewModels.Repository { IsBisectCommandRunning: false } repo &&
                repo.CanCreatePopup())
                await repo.ExecBisectCommandAsync(button.Tag as string);

            e.Handled = true;
        }

        private void OnRightPagePropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Control.IsVisibleProperty && sender is Control page)
            {
                var diffViewer = page.FindDescendantOfType<DiffView>();
                diffViewer?.ToggleHotkeyBindings(page.IsVisible);

                if (DataContext is ViewModels.Repository repo && !repo.IsDashboardVisible)
                    HideFileContentPane();
            }
        }

        public void ToggleSidebar()
        {
            if (_isSidebarCollapsed)
            {
                _isSidebarCollapsed = false;
                SidebarMinWidth = 200;
                SidebarWidth = new GridLength(_expandedSidebarWidth, GridUnitType.Pixel);
            }
            else
            {
                _expandedSidebarWidth = Math.Max(200, SidebarWidth.Value);
                _isSidebarCollapsed = true;
                SidebarMinWidth = 0;
                SidebarWidth = new GridLength(0);
            }
        }

        private void CalculateSidebarWidth()
        {
            var layout = ViewModels.Preferences.Instance.Layout;
            if (_isCommitSearchPanelVisible)
            {
                SidebarMinWidth = 200;
                SidebarWidth = new GridLength(layout.RepositorySearchCommitWidth, GridUnitType.Pixel);
            }
            else if (_isNormalSidebarVisible)
            {
                SidebarMinWidth = 200;
                SidebarWidth = new GridLength(layout.RepositorySidebarWidth, GridUnitType.Pixel);
            }
            else
            {
                SidebarMinWidth = 0;
                SidebarWidth = new GridLength(0, GridUnitType.Pixel);
            }
        }

        private bool _isChangesSidebarVisible = false;
        private bool _isInfoSidebarVisible = false;
        private bool _isFileSidebarVisible = true;
        private bool _isGitSidebarVisible = false;
        private bool _isSidebarCollapsed = false;
        private double _expandedSidebarWidth = 300;
        private bool _isNormalSidebarVisible = true;
        private bool _isCommitSearchPanelVisible = false;
        private double _sidebarMinWidth = 200;
        private GridLength _sidebarWidth;
        private ViewModels.Repository _subscribedRepo = null;
        private ViewModels.CommitDetail _subscribedDetail = null;
    }
}
