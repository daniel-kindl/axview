namespace AxView.Protocol;

/// <summary>One message between the launcher and a preview host. See <see cref="HostChannel"/>.</summary>
/// <param name="Kind">The meaning of the message.</param>
/// <param name="Text">The text of the message. The kind tells what it is.</param>
internal sealed record HostMessage(HostMessageKind Kind, string Text = "");
