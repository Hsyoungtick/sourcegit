using System.Collections.Generic;
using System.IO;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class WorkingCopyFileSearchResult
    {
        public string Path { get; init; } = string.Empty;
    }

    public class WorkingCopyFileRow : ObservableObject
    {
        public string Name { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public string FullPath { get; init; } = string.Empty;
        public int Depth { get; init; } = 0;
        public bool IsFolder { get; init; } = false;

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        private bool _isExpanded = false;
    }

    public static class WorkingCopyFileLoader
    {
        public static List<WorkingCopyFileRow> Load(string fullPath, string relativePath, int depth)
        {
            var rows = new List<WorkingCopyFileRow>();
            try
            {
                foreach (var dir in Directory.EnumerateDirectories(fullPath).OrderBy(x => x, System.StringComparer.OrdinalIgnoreCase))
                {
                    var name = System.IO.Path.GetFileName(dir);
                    if (name == ".git")
                        continue;

                    rows.Add(new WorkingCopyFileRow()
                    {
                        Name = name,
                        Path = Combine(relativePath, name),
                        FullPath = dir,
                        Depth = depth,
                        IsFolder = true,
                    });
                }

                foreach (var file in Directory.EnumerateFiles(fullPath).OrderBy(x => x, System.StringComparer.OrdinalIgnoreCase))
                {
                    var name = System.IO.Path.GetFileName(file);
                    rows.Add(new WorkingCopyFileRow()
                    {
                        Name = name,
                        Path = Combine(relativePath, name),
                        FullPath = file,
                        Depth = depth,
                        IsFolder = false,
                    });
                }
            }
            catch
            {
                // Ignore folders that cannot be enumerated.
            }

            return rows;
        }

        private static string Combine(string parent, string name)
        {
            return string.IsNullOrEmpty(parent) ? name : $"{parent}/{name}";
        }
    }
}
