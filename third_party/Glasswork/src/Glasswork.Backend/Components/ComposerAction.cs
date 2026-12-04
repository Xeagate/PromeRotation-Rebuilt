namespace Glasswork.Backend.Components;

/// <summary>What a <see cref="Composer"/> reports for a frame.</summary>
public enum ComposerAction
{
    /// <summary>Nothing happened this frame.</summary>
    None = 0,

    /// <summary>The draft was sent, by Enter without Shift or by the send button: <see cref="Composer.Sent"/> holds it and <see cref="Composer.Text"/> is empty again.</summary>
    Send = 1,

    /// <summary>The attach button was clicked.</summary>
    Attach = 2,
}
