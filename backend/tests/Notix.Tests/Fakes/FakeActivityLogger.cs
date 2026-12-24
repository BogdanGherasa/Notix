using Notix.Api.Logging;
using Notix.Api.Models.Enums;

namespace Notix.Tests.Fakes;

public class FakeActivityLogger : IActivityLogger
{
    public List<ActivityAction> Actions { get; } = new List<ActivityAction>();

    public void Log(ActivityAction action, int? userId, string? email, string? details = null)
    {
        Actions.Add(action);
    }

    public int Count(ActivityAction action)
    {
        int count = 0;
        foreach (ActivityAction logged in Actions)
        {
            if (logged == action)
            {
                count++;
            }
        }

        return count;
    }
}
