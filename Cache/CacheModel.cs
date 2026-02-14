namespace GitDiff.Cache
{
    public class CacheModel
    {
        public string? ProjectFolder { get; set; }
        public string? Branch { get; set; }
        public string? FirstCommit { get; set; }
        public string? SecondCommit { get; set; }
        public string? OutputFolder { get; set; }
    }
}
