using System.Collections.Generic;

namespace aznews.Models
{
    public class LookupViewModel
    {
        public string? Keyword { get; set; }
        public List<NotificationModel> Notifications { get; set; } = new();
    }
}