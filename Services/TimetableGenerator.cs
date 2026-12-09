using System.Globalization;
using System.Text;
using aznews.Areas.Admin.Models;
using aznews.Models;

namespace aznews.Services
{
    public class TimetableOptions
    {
        public int FirstDay = 2;        // Thứ 2
        public int LastDay = 7;         // Thứ 7
        public int PeriodsPerDay = 5;
        public int Attempts = 300;
        public int DefaultPeriods = 1;  // môn không có trong bảng dưới: 1 tiết/tuần

        // Số tiết/tuần theo tên môn (viết không dấu, chữ thường). Sửa theo trường bạn.
        public Dictionary<string, int> PeriodsPerWeek = new()
        {
            ["toan"] = 4, ["ngu van"] = 4, ["tieng anh"] = 3,
            ["vat ly"] = 2, ["hoa hoc"] = 2, ["sinh hoc"] = 2,
            ["the duc"] = 2, ["lich su"] = 1, ["dia ly"] = 1,
            ["gdcd"] = 1, ["tin hoc"] = 1, ["cong nghe"] = 1,
            ["am nhac"] = 1, ["my thuat"] = 1
        };

        public HashSet<string> HeavySubjects = new() { "toan", "ngu van", "tieng anh", "vat ly", "hoa hoc" };
    }

    public class TimetableResult
    {
        public List<tblTimetable> Items = new();
        public List<string> Problems = new();
        public int Unplaced;
    }

    public static class TimetableGenerator
    {
        public static string Norm(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var d = s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        class Lesson { public int ClassId, SubjectId, TeacherUserId, Need; public string SubjectName = ""; public bool Heavy; }
        class Place { public Lesson L = null!; public int Day, Period; }

        public static TimetableResult Generate(DataContext db, List<int> classIds, TimetableOptions opt, int? semesterId = null)
        {
            var res = new TimetableResult();
            var subjects = db.Subjects.Where(s => s.IsActive).ToList();
            var teachers = db.Teachers.Where(t => t.IsActive && t.TeacherUserID != null).ToList();
            int totalSlots = (opt.LastDay - opt.FirstDay + 1) * opt.PeriodsPerDay;

            // 1) Giáo viên theo môn (so chuyên môn với tên môn hoặc mã môn)
            var teachersBySubject = new Dictionary<int, List<int>>();
            foreach (var s in subjects)
            {
                var keys = new[] { Norm(s.SubjectName), Norm(s.SubjectCode) };
                teachersBySubject[s.SubjectID] = teachers
                    .Where(t => keys.Contains(Norm(t.Specialization)) && Norm(t.Specialization) != "")
                    .Select(t => t.TeacherUserID!.Value).ToList();
            }

            // 2) Tạo danh sách tiết cần xếp + chia giáo viên đều
            var load = new Dictionary<int, int>();
            var lessons = new List<Lesson>();
            foreach (var classId in classIds)
            {
                foreach (var s in subjects)
                {
                    var key = Norm(s.SubjectName);
                    int need = opt.PeriodsPerWeek.TryGetValue(key, out var n) ? n : opt.DefaultPeriods;
                    var cands = teachersBySubject[s.SubjectID];
                    if (cands.Count == 0)
                    {
                        if (classId == classIds[0])
                            res.Problems.Add($"Môn \"{s.SubjectName}\" chưa có giáo viên nào có chuyên môn trùng (hoặc giáo viên chưa có tài khoản).");
                        continue;
                    }
                    int tid = cands.OrderBy(c => load.GetValueOrDefault(c)).First();
                    load[tid] = load.GetValueOrDefault(tid) + need;
                    lessons.Add(new Lesson
                    {
                        ClassId = classId,
                        SubjectId = s.SubjectID,
                        SubjectName = s.SubjectName ?? "",
                        TeacherUserId = tid,
                        Need = need,
                        Heavy = opt.HeavySubjects.Contains(key)
                    });
                }
            }
            foreach (var kv in load.Where(k => k.Value > totalSlots))
                res.Problems.Add($"Giáo viên (TeacherUserID {kv.Key}) phải dạy {kv.Value} tiết, vượt số ô {totalSlots}/tuần. Tăng số tiết/ngày hoặc thêm giáo viên.");

            // 3) Chạy nhiều lần theo từng học kỳ, giữ bản tốt nhất
            int semSalt = (semesterId ?? 0) * 100003;
            List<Place>? bestPlaces = null; int bestUnplaced = int.MaxValue;
            for (int attempt = 0; attempt < opt.Attempts; attempt++)
            {
                var rng = new Random(semSalt + attempt * 7919 + 13);
                var (places, unplaced) = Run(lessons, load, opt, rng, attempt % 15);
                if (unplaced < bestUnplaced) { bestUnplaced = unplaced; bestPlaces = places; }
                if (bestUnplaced == 0) break;
            }

            res.Unplaced = bestUnplaced == int.MaxValue ? 0 : bestUnplaced;
            if (bestPlaces != null)
                res.Items = bestPlaces.Select(p => new tblTimetable
                {
                    ClassID = p.L.ClassId,
                    SubjectName = p.L.SubjectName,
                    TeacherUserID = p.L.TeacherUserId,
                    DayOfWeek = p.Day,
                    Period = p.Period,
                    Room = null,
                    IsActive = true,
                    SemesterID = semesterId
                }).ToList();
            if (res.Unplaced > 0)
                res.Problems.Add($"Còn {res.Unplaced} tiết chưa xếp được (quá chặt). Thử tăng số tiết/ngày hoặc giảm số tiết/tuần.");
            return res;
        }

        static (List<Place>, int) Run(List<Lesson> lessons, Dictionary<int, int> load,
                                      TimetableOptions opt, Random rng, int jitter)
        {
            var places = new List<Place>();
            var classBusy = new Dictionary<(int, int, int), Place>();
            var teacherBusy = new Dictionary<(int, int, int), Place>();
            var subjDay = new Dictionary<(int, int, int), int>();
            int unplaced = 0;

            void Add(Lesson l, int d, int p)
            {
                var pl = new Place { L = l, Day = d, Period = p };
                places.Add(pl);
                classBusy[(l.ClassId, d, p)] = pl;
                teacherBusy[(l.TeacherUserId, d, p)] = pl;
                var k = (l.ClassId, l.SubjectId, d);
                subjDay[k] = subjDay.GetValueOrDefault(k) + 1;
            }
            void Remove(Place pl)
            {
                classBusy.Remove((pl.L.ClassId, pl.Day, pl.Period));
                teacherBusy.Remove((pl.L.TeacherUserId, pl.Day, pl.Period));
                subjDay[(pl.L.ClassId, pl.L.SubjectId, pl.Day)]--;
            }
            void Move(Place pl, int d, int p)
            {
                Remove(pl);
                pl.Day = d; pl.Period = p;
                classBusy[(pl.L.ClassId, d, p)] = pl;
                teacherBusy[(pl.L.TeacherUserId, d, p)] = pl;
                var k = (pl.L.ClassId, pl.L.SubjectId, d);
                subjDay[k] = subjDay.GetValueOrDefault(k) + 1;
            }

            bool Eject(Lesson l)
            {
                for (int d = opt.FirstDay; d <= opt.LastDay; d++)
                    for (int p = 1; p <= opt.PeriodsPerDay; p++)
                    {
                        if (classBusy.ContainsKey((l.ClassId, d, p))) continue;
                        if (!teacherBusy.TryGetValue((l.TeacherUserId, d, p), out var other)) continue;
                        for (int d2 = opt.FirstDay; d2 <= opt.LastDay; d2++)
                            for (int p2 = 1; p2 <= opt.PeriodsPerDay; p2++)
                            {
                                if (d2 == d && p2 == p) continue;
                                if (classBusy.ContainsKey((other.L.ClassId, d2, p2))) continue;
                                if (teacherBusy.ContainsKey((other.L.TeacherUserId, d2, p2))) continue;
                                Move(other, d2, p2);
                                Add(l, d, p);
                                return true;
                            }
                    }
                return false;
            }

            bool PlaceOne(Lesson l)
            {
                int bestScore = int.MaxValue, bd = 0, bp = 0;
                for (int d = opt.FirstDay; d <= opt.LastDay; d++)
                    for (int p = 1; p <= opt.PeriodsPerDay; p++)
                    {
                        if (classBusy.ContainsKey((l.ClassId, d, p))) continue;
                        if (teacherBusy.ContainsKey((l.TeacherUserId, d, p))) continue;

                        int sc = 0;
                        int same = subjDay.GetValueOrDefault((l.ClassId, l.SubjectId, d));
                        sc += same * 60 + (same >= 2 ? 400 : 0);                       // tránh dồn 1 môn/ngày
                        sc += l.Heavy ? (p - 1) * 4 : (opt.PeriodsPerDay - p) * 3;      // môn nặng lên đầu
                        if (p > 1 && !classBusy.ContainsKey((l.ClassId, d, p - 1))) sc += 25; // tránh tiết trống
                        sc += rng.Next(0, 6);

                        if (sc < bestScore) { bestScore = sc; bd = d; bp = p; }
                    }
                if (bestScore != int.MaxValue) { Add(l, bd, bp); return true; }
                return Eject(l);
            }

            var order = lessons
                .OrderByDescending(l => load.GetValueOrDefault(l.TeacherUserId) * 10 + l.Need + rng.Next(0, 1 + jitter * 3))
                .ToList();

            foreach (var l in order)
                for (int i = 0; i < l.Need; i++)
                    if (!PlaceOne(l)) unplaced++;

            return (places, unplaced);
        }
    }
}