using LibGit2Sharp;

namespace GitDiff
{
    public class CommitItem
    {
        public required ObjectId Id { get; set; }
        public required string Label { get; set; }
        public static List<CommitItem> FromModel(ICommitLog commits)
        {
            return commits.OrderByDescending(com => com.Committer.When)
                .Select(com => new CommitItem { Id = com.Id, Label = com.Message })
                .ToList();
        }
    }
}