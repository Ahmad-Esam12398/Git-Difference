using GitDiff.Cache;
using LibGit2Sharp;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Concurrent;

namespace GitDiff
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Repository _repo;
        private bool _isLoadingCache;
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }


        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFolderDialog()
            {
                Title = "Open File Dialogue",
                Multiselect = false
            };
            if (openFileDialog.ShowDialog() == true)
            {
                var choosenFolder = openFileDialog.FolderName;
                txt_folder_path.Text = choosenFolder;
                var repo = new Repository(choosenFolder) ?? throw new NullReferenceException("Repo Not Found");
                _repo = repo;
                var branches = repo.Branches.Where(br => !br.IsRemote);
                combo_branches.ItemsSource = branches;
                combo_branches.IsEnabled = true;
                await SaveCacheAsync();
            }
        }

        private async void combo_branches_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is not ComboBox box)
                return;
            if (box.SelectedItem is not Branch branch)
                return;

            LoadCommitsForBranch(branch);
            await SaveCacheAsync();
        }

        private async void Button2_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFolderDialog()
            {
                Title = "Choose Output Folder",
                Multiselect = false
            };
            if (openFileDialog.ShowDialog() == true)
            {
                var choosenFolder = openFileDialog.FolderName;
                txt_output_folder.Text = choosenFolder;
                await SaveCacheAsync();
            }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCacheAsync();
        }

        private async void combo_first_commit_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            await SaveCacheAsync();
        }

        private async void combo_second_commit_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            await SaveCacheAsync();
        }

        private void LoadCommitsForBranch(Branch branch)
        {
            var commits = branch.Commits;
            combo_first_commit.ItemsSource = combo_second_commit.ItemsSource = CommitItem.FromModel(commits);
            combo_first_commit.IsEnabled = combo_second_commit.IsEnabled = true;
        }

        private async Task LoadCacheAsync()
        {
            _isLoadingCache = true;
            try
            {
                var cache = await CachingService.GetCacheAsync();

                if (!string.IsNullOrWhiteSpace(cache.ProjectFolder) && Directory.Exists(cache.ProjectFolder))
                {
                    txt_folder_path.Text = cache.ProjectFolder;
                    _repo = new Repository(cache.ProjectFolder);
                    var branches = _repo.Branches.Where(br => !br.IsRemote);
                    combo_branches.ItemsSource = branches;
                    combo_branches.IsEnabled = true;

                    if (!string.IsNullOrWhiteSpace(cache.Branch))
                    {
                        var branch = branches.FirstOrDefault(br =>
                            string.Equals(br.FriendlyName, cache.Branch, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(br.CanonicalName, cache.Branch, StringComparison.OrdinalIgnoreCase));

                        if (branch != null)
                        {
                            combo_branches.SelectedItem = branch;
                            LoadCommitsForBranch(branch);

                            if (combo_first_commit.ItemsSource is IEnumerable<CommitItem> commitItems)
                            {
                                if (!string.IsNullOrWhiteSpace(cache.FirstCommit))
                                {
                                    combo_first_commit.SelectedItem = commitItems.FirstOrDefault(c =>
                                        string.Equals(c.Id.Sha, cache.FirstCommit, StringComparison.OrdinalIgnoreCase));
                                }
                                if (!string.IsNullOrWhiteSpace(cache.SecondCommit))
                                {
                                    combo_second_commit.SelectedItem = commitItems.FirstOrDefault(c =>
                                        string.Equals(c.Id.Sha, cache.SecondCommit, StringComparison.OrdinalIgnoreCase));
                                }
                            }
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(cache.OutputFolder))
                {
                    txt_output_folder.Text = cache.OutputFolder;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load cache: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isLoadingCache = false;
            }
        }

        private Task SaveCacheAsync()
        {
            if (_isLoadingCache)
                return Task.CompletedTask;

            var branch = combo_branches.SelectedItem as Branch;
            var firstCommit = combo_first_commit.SelectedItem as CommitItem;
            var secondCommit = combo_second_commit.SelectedItem as CommitItem;

            var model = new CacheModel
            {
                ProjectFolder = txt_folder_path.Text,
                Branch = branch?.FriendlyName,
                FirstCommit = firstCommit?.Id.Sha,
                SecondCommit = secondCommit?.Id.Sha,
                OutputFolder = txt_output_folder.Text
            };

            return CachingService.SetCacheAsync(model);
        }

        private async void Btn_apply_click(object sender, RoutedEventArgs e)
        {
            bool flowControl = ValidateCanApply();
            if (!flowControl)
            {
                return;
            }
            var branch = _repo.Branches[combo_branches.SelectedItem.ToString()];
            var firstCommit = branch.Commits.FirstOrDefault(com => com.Id == (combo_first_commit.SelectedItem as CommitItem)?.Id);
            var secondCommit = branch.Commits.FirstOrDefault(com => com.Id == (combo_second_commit.SelectedItem as CommitItem)?.Id);

            ICommitLog commitsBetween = GetCommitsBetweenTwoCommits(firstCommit, secondCommit);
            // thread-safe containers (use value just as placeholder)
            var copied = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
            var deleted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var exclusiveOutputPath = new string(txt_output_folder.Text);
            foreach (var commit in commitsBetween)
            {
                var parent = commit.Parents.FirstOrDefault();
                TreeChanges changes;
                try
                {
                    changes = _repo.Diff.Compare<TreeChanges>(parent?.Tree, commit.Tree);
                }
                catch (Exception ex)
                {
                    // If diff fails for a particular commit, skip it but notify user
                    MessageBox.Show($"Failed to compute changes for commit {commit.Id}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    continue;
                }

                string outputPathSource = new(txt_output_folder.Text);
                List<Task> allTasks = [];
                foreach(var change in changes)
                {
                    string outputPath = new(outputPathSource);
                    switch (change.Status)
                    {
                        case ChangeKind.Added:
                        case ChangeKind.Modified:
                        case ChangeKind.Copied:
                            allTasks.Add(_ = Task.Run(async () => { await ExecuteChangeForAddAsync(commit, change, outputPath, copied); }));
                            break;
                        case ChangeKind.Deleted:
                            await ExecuteChangeForDeleteAsync(change, deleted);
                            break;
                    }
                }
                await Task.WhenAll(allTasks);
            }

            // If there are deleted items, write them once (use deleted.Keys)
            if (deleted.Count > 0)
            {
                try
                {
                    var deletedFile = System.IO.Path.Combine(txt_output_folder.Text, "Deleted.txt");
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(deletedFile) ?? txt_output_folder.Text);
                    // write one path per line
                    await File.WriteAllLinesAsync(deletedFile, deleted).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed writing Deleted.txt: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            MessageBox.Show("Copy completed", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            var cacheModel = new CacheModel
            {
                ProjectFolder = txt_folder_path.Text,
                Branch = branch.Reference.ToString(),
                FirstCommit = firstCommit?.Id.ToString(),
                SecondCommit = secondCommit?.Id.ToString(),
                OutputFolder = new string(exclusiveOutputPath)
            };
            await CachingService.SetCacheAsync(cacheModel);
        }

        private static async Task ExecuteChangeForAddAsync(Commit commit, TreeEntryChanges change, string outputPath, ConcurrentDictionary<string, byte> copied)
        {
            // atomic check-and-add; TryAdd returns false if key already present
            if (!copied.TryAdd(change.Path, 0))
                return;

            // Preserve repository relative path in the output folder
            var relativePath = change.Path.Replace('/', System.IO.Path.DirectorySeparatorChar);
            var destinationPath = System.IO.Path.Combine(outputPath, relativePath);
            var destinationDir = System.IO.Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(destinationDir))
                Directory.CreateDirectory(destinationDir);
            var treeEntry = commit.Tree[change.Path];
            if (treeEntry?.Target is Blob blob)
            {
                try
                {
                    using var contentStream = blob.GetContentStream();
                    // await the copy so the task completes only after I/O finishes
                    using var destStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                    await contentStream.CopyToAsync(destStream).ConfigureAwait(false);
                }
                catch (IOException ioEx)
                {
                    MessageBox.Show($"IO error while writing '{destinationPath}': {ioEx.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error while extracting '{change.Path}' from commit {commit.Id}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private static async Task ExecuteChangeForDeleteAsync(TreeEntryChanges change, HashSet<string> deleted)
        {
            if (!deleted.Add(change.Path))
                return;
        }

        private ICommitLog GetCommitsBetweenTwoCommits(Commit? firstCommit, Commit? secondCommit)
        {
            var maybeRange = _repo.Commits.QueryBy(new CommitFilter { IncludeReachableFrom = firstCommit, ExcludeReachableFrom = secondCommit });
            if (!maybeRange.Any())
            {
                var commitsBetween = _repo.Commits.QueryBy(new CommitFilter { IncludeReachableFrom = secondCommit, ExcludeReachableFrom = firstCommit });
                return commitsBetween;
            }
            else
            {
                return maybeRange;
            }
        }

        private bool ValidateCanApply()
        {
            if (combo_first_commit.SelectedItem == null)
            {
                MessageBox.Show("Please Choose First Commit First", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (combo_second_commit.SelectedItem == null)
            {
                MessageBox.Show("Please Choose Second Commit First", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (string.IsNullOrWhiteSpace(txt_output_folder.Text))
            {
                MessageBox.Show("Please Choose Output Folder", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            return true;
        }
    }
}