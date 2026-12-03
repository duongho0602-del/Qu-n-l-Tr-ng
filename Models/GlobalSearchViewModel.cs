using System.Collections.Generic;

namespace aznews.Models
{
    public class GlobalSearchViewModel
    {
        public string Query { get; set; } = "";
        public List<GlobalSearchGroup> Groups { get; set; } = new();
        public List<string> Errors { get; set; } = new();
    }

    public class GlobalSearchGroup
    {
        public string Label { get; set; } = "";
        public List<GlobalSearchHit> Hits { get; set; } = new();
    }

    public class GlobalSearchHit
    {
        public string Title { get; set; } = "";
        public string Detail { get; set; } = "";
    }
}