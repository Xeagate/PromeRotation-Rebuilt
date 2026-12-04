namespace Glasswork.Backend;

/// <summary>
/// A validation rule for a form field: true when <paramref name="value"/> is acceptable, false with the message to show
/// in <paramref name="error"/> when it is not. A form runs it only when the value changed since it last ran, and shows
/// the message it returned until the value changes again, so keep the rule in a field (a static lambda allocates once)
/// and return a message it already holds, never one it builds per call.
/// </summary>
/// <typeparam name="T">The field's value type: <see cref="string"/>, <see cref="int"/> or <see cref="float"/>.</typeparam>
public delegate bool FieldRule<T>(in T value, out string? error);
