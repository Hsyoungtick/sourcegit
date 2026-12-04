using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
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

        public static readonly DirectProperty<Repository, bool> IsFileContentPaneVisibleProperty =
            AvaloniaProperty.RegisterDirect<Repository, bool>(
                nameof(IsFileContentPaneVisible),
                static o => o.IsFileContentPaneVisible,
                static (o, v) => o.IsFileContentPaneVisible = v);

        public bool IsFileContentPaneVisible
        {
            get => _isFileContentPaneVisible;
            set => SetAndRaise(IsFileContentPaneVisibleProperty, ref _isFileContentPaneVisible, value);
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
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            UpdateLeftSidebarLayout();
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
            SwitchSidebarMode(true, false, false);
        }

        private void OnSwitchToGitSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(false, false, true);
        }

        private void OnSwitchToFileSidebar(object _, RoutedEventArgs e)
        {
            SwitchSidebarMode(false, true, false);
        }

        private void SwitchSidebarMode(bool changes, bool files, bool git)
        {
            IsChangesSidebarVisible = changes;
            IsFileSidebarVisible = files;
            IsGitSidebarVisible = git;

            BtnChangesSidebar.IsChecked = changes;
            BtnFileSidebar.IsChecked = files;
            BtnGitSidebar.IsChecked = git;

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

                var stage = new MenuItem() { Header = App.Text("FileCM.Stage") };
                stage.Click += async (_, ev) =>
                {
                    await wc.StageChangesAsync(selection.Changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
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

                var discard = new MenuItem() { Header = App.Text("FileCM.Discard") };
                discard.Click += (_, ev) =>
                {
                    wc.Discard(selection.Changes, SidebarUnstagedChangesView.GetNextChangeWithoutSelection());
                    ev.Handled = true;
                };
                menu.Items.Add(discard);

                var stash = new MenuItem() { Header = App.Text("FileCM.Stash") };
                stash.Click += (_, ev) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.StashChanges(repo, selection.Changes));
                    ev.Handled = true;
                };
                menu.Items.Add(stash);

                menu.Open(ctl);
                e.Handled = true;
            }
        }

        private void OnSidebarStagedContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is ViewModels.Repository { WorkingCopy: { SelectedStaged: { Count: > 0 } selection } wc } &&
                sender is Control ctl)
            {
                var menu = new ContextMenu();

                var unstage = new MenuItem() { Header = App.Text("FileCM.Unstage") };
                unstage.Click += async (_, ev) =>
                {
                    await wc.UnstageChangesAsync(selection.Changes, SidebarStagedChangesView.GetNextChangeWithoutSelection());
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

                menu.Open(ctl);
                e.Handled = true;
            }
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
                    ShowFileContentPane();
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

            repo.PreviewWorkingCopyChange(change);
            ShowFileContentPane();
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
            if (_isFileContentPaneVisible)
                return;

            var column = MainBody.ColumnDefinitions[2];
            column.MinWidth = 200;
            column.Width = new GridLength(_filePaneWidth);
            IsFileContentPaneVisible = true;
        }

        private void HideFileContentPane()
        {
            if (!_isFileContentPaneVisible)
                return;

            var column = MainBody.ColumnDefinitions[2];
            if (column.Width.GridUnitType == GridUnitType.Pixel)
                _filePaneWidth = Math.Max(200, column.Width.Value);

            column.MinWidth = 0;
            column.Width = new GridLength(0);
            IsFileContentPaneVisible = false;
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
        private bool _isFileSidebarVisible = true;
        private bool _isGitSidebarVisible = false;
        private bool _isFileContentPaneVisible = false;
        private double _filePaneWidth = 360;
        private bool _isNormalSidebarVisible = true;
        private bool _isCommitSearchPanelVisible = false;
        private double _sidebarMinWidth = 200;
        private GridLength _sidebarWidth;
    }
}
