using System.Text;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>
/// Built-in question matching (FR-36.1): scores each topic by the words in the question. Runs inside Workora; nothing is sent anywhere.
/// </summary>
public static class AssistantIntentMatcher
{
    private const int Weak = 1;
    private const int Strong = 2;
    private const int Strongest = 3;

    /// <summary>Topics in the order that wins a tie.</summary>
    private static readonly AssistantTopic[] TieOrder =
    [
        AssistantTopic.Policies, AssistantTopic.LeaveBalance, AssistantTopic.Payslip, AssistantTopic.AttendanceMonth,
        AssistantTopic.AttendanceToday, AssistantTopic.Documents, AssistantTopic.Tasks, AssistantTopic.Holidays
    ];

    /// <summary>Matches a question to a topic.</summary>
    public static AssistantMatch Match(string question)
    {
        var text = Normalize(question);
        var scores = new Dictionary<AssistantTopic, int>
        {
            [AssistantTopic.Policies] = Score(text, AssistantKeywords.PolicyStrong, Strongest),
            [AssistantTopic.LeaveBalance] = Score(text, AssistantKeywords.LeaveStrong, Strong) + Score(text, AssistantKeywords.LeaveWeak, Weak),
            [AssistantTopic.Payslip] = Score(text, AssistantKeywords.PayslipStrong, Strong) + Score(text, AssistantKeywords.PayslipWeak, Weak),
            [AssistantTopic.AttendanceMonth] = Score(text, AssistantKeywords.MonthStrong, Strong) + Score(text, AssistantKeywords.AttendanceWeak, Weak),
            [AssistantTopic.AttendanceToday] = Score(text, AssistantKeywords.TodayStrong, Strong) + Score(text, AssistantKeywords.AttendanceWeak, Weak),
            [AssistantTopic.Documents] = Score(text, AssistantKeywords.DocumentStrong, Strong) + Score(text, AssistantKeywords.DocumentWeak, Weak),
            [AssistantTopic.Tasks] = Score(text, AssistantKeywords.TaskStrong, Strong) + Score(text, AssistantKeywords.TaskWeak, Weak),
            [AssistantTopic.Holidays] = Score(text, AssistantKeywords.HolidayStrong, Strong)
        };

        // "Today" or "month" on its own says nothing about attendance.
        if (Score(text, AssistantKeywords.AttendanceWeak, Weak) == 0 && Score(text, AssistantKeywords.TodayStrong, Strong) == 0)
        {
            scores[AssistantTopic.AttendanceMonth] = 0;
        }

        var best = TieOrder.OrderByDescending(t => scores[t]).First();
        if (scores[best] == 0)
        {
            return new AssistantMatch(null, null, Score(text, AssistantKeywords.Help, Weak) > 0);
        }

        return new AssistantMatch(best, best == AssistantTopic.Policies ? SearchOf(text) : null, false);
    }

    /// <summary>Lower case, letters and digits only, words split by single spaces, padded with a space on each side.</summary>
    private static string Normalize(string question)
    {
        var builder = new StringBuilder(" ");
        foreach (var c in question.ToLowerInvariant())
        {
            if (c == '\'' || c == '’') continue;
            builder.Append(char.IsLetterOrDigit(c) || c == '-' ? c : ' ');
        }
        builder.Append(' ');
        return " " + string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)) + " ";
    }

    /// <summary>The weight times the number of words or phrases found.</summary>
    private static int Score(string text, IEnumerable<string> words, int weight) =>
        words.Count(w => text.Contains(" " + w + " ", StringComparison.Ordinal)) * weight;

    /// <summary>The question's words that are not stop words, or null.</summary>
    private static string? SearchOf(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 1 && !AssistantKeywords.SearchStopWords.Contains(w))
            .ToList();
        if (words.Count == 0) return null;
        var search = string.Join(' ', words);
        return search.Length > AssistantLimits.MaxSearchLength ? search[..AssistantLimits.MaxSearchLength].Trim() : search;
    }
}
