using Workora.Application.Features.OrgChart.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.OrgChart.Common;

/// <summary>Works out the reporting and department trees from flat rows. Pure, so the shape is tested without a database.</summary>
public static class OrgChartBuilder
{
    /// <summary>Builds the chart.</summary>
    /// <param name="companies">The companies shown.</param>
    /// <param name="people">Their people.</param>
    /// <param name="departments">Their departments.</param>
    /// <param name="allCompanies">Whether every company is shown.</param>
    /// <param name="canSeeAllCompanies">Whether the caller may ask for every company.</param>
    /// <returns>The chart, people and departments ordered by name.</returns>
    public static OrgChartDto Build(IReadOnlyList<OrgChartCompanyRow> companies, IReadOnlyList<OrgChartPersonRow> people,
        IReadOnlyList<OrgChartDepartmentRow> departments, bool allCompanies, bool canSeeAllCompanies)
    {
        var personById = people.ToDictionary(p => p.Id);
        var managers = Untangle(people.ToDictionary(p => p.Id, p => p.ManagerId is int m && m != p.Id && personById.TryGetValue(m, out var mp)
            && mp.CompanyId == p.CompanyId ? m : (int?)null));
        var (reports, team, personLevel) = Measure(managers);

        var departmentById = departments.ToDictionary(d => d.Id);
        var parents = Untangle(departments.ToDictionary(d => d.Id, d => d.ParentDepartmentId is int pid && pid != d.Id
            && departmentById.TryGetValue(pid, out var pd) && pd.CompanyId == d.CompanyId ? pid : (int?)null));
        var (_, _, departmentLevel) = Measure(parents);
        var own = people.GroupBy(p => p.DepartmentId).ToDictionary(g => g.Key, g => g.Count());
        var headcount = new Dictionary<int, int>();
        foreach (var d in departments.OrderByDescending(d => departmentLevel[d.Id]))
        {
            headcount[d.Id] = headcount.GetValueOrDefault(d.Id) + own.GetValueOrDefault(d.Id);
            if (parents[d.Id] is int parent) headcount[parent] = headcount.GetValueOrDefault(parent) + headcount[d.Id];
        }

        static string Name(OrgChartPersonRow p) => $"{p.FirstName} {p.LastName}".Trim();
        Guid? UuidOf(int? id) => id is int key ? personById[key].Uuid : null;
        var personDtos = people
            .OrderBy(Name, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id)
            .Select(p => new OrgChartPersonDto(p.Uuid, p.CompanyUuid, p.EmployeeCode, Name(p), p.DesignationTitle, p.DepartmentUuid,
                departmentById.TryGetValue(p.DepartmentId, out var d) ? d.Name : null, p.BranchName, UuidOf(managers[p.Id]), reports[p.Id], team[p.Id],
                personLevel[p.Id]))
            .ToList();
        var departmentDtos = departments
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ThenBy(d => d.Id)
            .Select(d =>
            {
                var head = d.HeadEmployeeId is int h && personById.TryGetValue(h, out var hp) && hp.CompanyId == d.CompanyId ? hp : null;
                return new OrgChartDepartmentDto(d.Uuid, d.CompanyUuid, d.Code, d.Name, parents[d.Id] is int parent ? departmentById[parent].Uuid : null,
                    head?.Uuid, head is null ? null : Name(head), own.GetValueOrDefault(d.Id), headcount[d.Id], departmentLevel[d.Id]);
            })
            .ToList();

        return new OrgChartDto(allCompanies, canSeeAllCompanies, companies.Select(c => new OrgChartCompanyDto(c.Uuid, c.Name)).ToList(),
            personDtos, departmentDtos);
    }

    /// <summary>Breaks every loop of parent links (A reports to B, B to A) by cutting the link where the loop closes, lowest id first.</summary>
    private static Dictionary<int, int?> Untangle(Dictionary<int, int?> parentOf)
    {
        var done = new HashSet<int>();
        foreach (var start in parentOf.Keys.Order())
        {
            var path = new List<int>();
            var onPath = new HashSet<int>();
            var current = start;
            while (!done.Contains(current))
            {
                if (!onPath.Add(current))
                {
                    parentOf[current] = null;
                    break;
                }

                path.Add(current);
                if (parentOf[current] is not int parent) break;
                current = parent;
            }

            done.UnionWith(path);
        }

        return parentOf;
    }

    /// <summary>Children, everyone below and depth of each node of a forest.</summary>
    private static (Dictionary<int, int> Children, Dictionary<int, int> Below, Dictionary<int, int> Level) Measure(Dictionary<int, int?> parentOf)
    {
        var level = new Dictionary<int, int>();
        int Depth(int id)
        {
            var chain = new Stack<int>();
            var current = id;
            while (!level.ContainsKey(current) && parentOf[current] is int parent)
            {
                chain.Push(current);
                current = parent;
            }

            var depth = level.TryGetValue(current, out var known) ? known : level[current] = 0;
            while (chain.Count > 0) level[chain.Pop()] = ++depth;
            return level[id];
        }

        foreach (var id in parentOf.Keys) Depth(id);
        var children = parentOf.Keys.ToDictionary(id => id, _ => 0);
        var below = parentOf.Keys.ToDictionary(id => id, _ => 0);
        foreach (var id in parentOf.Keys.OrderByDescending(id => level[id]))
        {
            if (parentOf[id] is not int parent) continue;
            children[parent]++;
            below[parent] += below[id] + 1;
        }

        return (children, below, level);
    }
}
