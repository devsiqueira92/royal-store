using System.Reflection;

namespace RoyalStore.Infrastructure.Tests;

/// <summary>Stand-ins for a handler's dependencies: only the members a test names answer, the rest return an
/// empty result.</summary>
public static class Fakes
{
    public static T Fake<T>(params (string Member, Func<object?[], object?> Answer)[] answers) where T : class
    {
        var proxy = DispatchProxy.Create<T, FakeProxy>();
        ((FakeProxy)(object)proxy).Answers = answers.ToDictionary(a => a.Member, a => a.Answer);
        return proxy;
    }

    public class FakeProxy : DispatchProxy
    {
        internal Dictionary<string, Func<object?[], object?>> Answers { get; set; } = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (Answers.TryGetValue(method!.Name, out var answer))
                return answer(args ?? []);

            var type = method.ReturnType;
            if (type == typeof(Task))
                return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
                return typeof(FakeProxy).GetMethod(nameof(Empty), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(type.GetGenericArguments()).Invoke(null, null);

            return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
        }

        private static Task<TResult> Empty<TResult>()
        {
            var type = typeof(TResult);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>))
                return Task.FromResult((TResult)Activator.CreateInstance(
                    typeof(Dictionary<,>).MakeGenericType(type.GetGenericArguments()))!);
            return Task.FromResult(default(TResult)!);
        }
    }
}
