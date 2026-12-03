using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using aznews.Models;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class GlobalSearchController : Controller
    {
        private readonly DataContext _context;

        public GlobalSearchController(DataContext context)
        {
            _context = context;
        }


        private static readonly (string Label, string Table)[] Sources =
        {
            ("Học sinh", "tblStudent"),
            ("Giáo viên", "tblTeacher"),
            ("Lớp học", "tblSchoolGradeClass"),
            ("Môn học", "tblSubject"),
            ("Thông báo", "tblNotification")
        };

        private static readonly ConcurrentDictionary<string, List<string>> ColumnCache = new();


        public async Task<IActionResult> Index(string? q)
        {
            var vm = new GlobalSearchViewModel { Query = (q ?? "").Trim() };
            if (vm.Query.Length > 0)
            {
                vm.Groups = await SearchAsync(vm.Query, 20, vm.Errors);
            }
            return View(vm);
        }


        [HttpGet]
        public async Task<IActionResult> Suggest(string? q)
        {
            q = (q ?? "").Trim();
            if (q.Length < 2) return Json(new List<object>());

            var groups = await SearchAsync(q, 4, new List<string>());
            return Json(groups.Select(g => new
            {
                label = g.Label,
                items = g.Hits.Select(h => new { title = h.Title, detail = h.Detail })
            }));
        }

        private async Task<List<GlobalSearchGroup>> SearchAsync(string q, int take, List<string> errors)
        {
            var result = new List<GlobalSearchGroup>();


            var pattern = "%" + q.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            await _context.Database.OpenConnectionAsync();
            try
            {
                var conn = _context.Database.GetDbConnection();

                foreach (var (label, table) in Sources)
                {
                    try
                    {
                        var cols = await GetTextColumnsAsync(conn, table);
                        if (cols.Count == 0) continue;

                        var titleCol = PickTitleColumn(cols);

                        // Không phân biệt hoa thường và (phần lớn) không phân biệt dấu
                        var where = string.Join(" OR ", cols.Select(c =>
                            $"[{c.Replace("]", "]]")}] COLLATE Latin1_General_CI_AI LIKE @q"));

                        await using var cmd = conn.CreateCommand();
                        cmd.CommandText = $"SELECT TOP ({take}) * FROM [dbo].[{table}] WHERE {where}";
                        var p = cmd.CreateParameter();
                        p.ParameterName = "@q";
                        p.Value = pattern;
                        cmd.Parameters.Add(p);

                        var group = new GlobalSearchGroup { Label = label };

                        await using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            string Get(string col) => reader[col] as string ?? "";

                            var title = Get(titleCol);
                            var details = cols
                                .Where(c => c != titleCol)
                                .Select(Get)
                                .Where(v => v.Length > 0)
                                .Take(2)
                                .Select(v => v.Length > 60 ? v[..60] + "…" : v);

                            group.Hits.Add(new GlobalSearchHit
                            {
                                Title = title.Length > 0 ? title : "(không có tên)",
                                Detail = string.Join(", ", details)
                            });
                        }

                        if (group.Hits.Count > 0) result.Add(group);
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{table}: {ex.Message}");
                    }
                }
            }
            finally
            {
                await _context.Database.CloseConnectionAsync();
            }

            return result;
        }


        private static async Task<List<string>> GetTextColumnsAsync(DbConnection conn, string table)
        {
            if (ColumnCache.TryGetValue(table, out var cached)) return cached;

            var cols = new List<string>();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT TOP 0 * FROM [dbo].[{table}]";
            await using var reader = await cmd.ExecuteReaderAsync();

            for (var i = 0; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                if (reader.GetFieldType(i) == typeof(string) &&
                    !name.Contains("pass", StringComparison.OrdinalIgnoreCase))
                {
                    cols.Add(name);
                }
            }

            if (cols.Count > 0) ColumnCache[table] = cols;
            return cols;
        }


        private static string PickTitleColumn(List<string> cols)
        {
            foreach (var key in new[] { "fullname", "name", "title" })
            {
                var hit = cols.FirstOrDefault(c => c.Contains(key, StringComparison.OrdinalIgnoreCase));
                if (hit != null) return hit;
            }
            return cols[0];
        }
    }
}