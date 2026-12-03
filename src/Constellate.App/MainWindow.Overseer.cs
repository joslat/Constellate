namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderOverseerGuidance(SessionNode session)
    {
        if (OverseerGuidance.At(_controller.Scene, session) is not { } guidance) return;
        Section(_controller.IsReplay ? "OVERSEER GUIDANCE · SELECTED TIME" : "OVERSEER");
        Detail(guidance.Title, name: "OverseerGuidanceTitle");
        Detail(guidance.Detail);
        if (guidance.Packet is { } packet) Link("Earlier recorded packet", packet);
        if (guidance.Revision is { } revision) Link(guidance.Packet is null ? "Inspect recorded proposal" : "Approved revision at this time", revision);
        if (guidance.Draft is { } draft && !_controller.IsReplay && !BrowsingArchive &&
            _workspace is { } owner && owner.OwnedBriefControls(session).Activity.CanFollowUp)
        {
            var button = ActionButton("Prepare a follow-up…", () => OpenFollowUp(owner, session, draft));
            button.Name = "OverseerPrepareFollowUp";
            button.Tag = session.Id;
            _details.Children.Add(button);
        }
    }
}
