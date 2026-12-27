using Microsoft.Extensions.Options;

namespace BuildingApp.Security;

/// <summary>
/// Sign-ins are checked one at a time, so that wrong passwords sent together are all counted.
/// The line in front is of limited length.
/// </summary>
public class SignInQueue(IOptions<SignInLimits> limits)
{
    private readonly SemaphoreSlim turn = new(1, 1);
    private int inLine;

    public int InLine => Volatile.Read(ref inLine);

    /// <summary>
    /// Waits for the turn; dispose the result to give it up. Null when the line is full. A visitor
    /// who leaves while waiting gives up the place.
    /// </summary>
    public async Task<IDisposable?> EnterAsync(CancellationToken cancellation)
    {
        if (Interlocked.Increment(ref inLine) > limits.Value.InLine)
        {
            Interlocked.Decrement(ref inLine);
            return null;
        }

        try
        {
            await turn.WaitAsync(cancellation);
        }
        catch
        {
            Interlocked.Decrement(ref inLine);
            throw;
        }

        return new Turn(this);
    }

    private sealed class Turn(SignInQueue queue) : IDisposable
    {
        public void Dispose()
        {
            Interlocked.Decrement(ref queue.inLine);
            queue.turn.Release();
        }
    }
}
