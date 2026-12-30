using Doomer.Resources;
using Doomer.Services;

namespace Doomer.Forms
{
    // Picks a WAD for the user when they can't decide.
    public partial class Doomer
    {
        // The listed WADs, so the search and the filters narrow it down, but the ones already open.
        private List<Button> PlayableWads() => [.. VisibleWads().Where(b => !_runningBatches.Contains((string)b.Tag!))];

        private void PlayRandomToolStripMenuItem_Click(object? sender, EventArgs e) => PlayRandom();

        private void PlayRandom()
        {
            var wads = PlayableWads();
            string? picked = null;

            while ((picked = RandomPick.Next([.. wads.Select(b => b.Name)], picked, Random.Shared)) is not null)
            {
                var wad = wads.First(b => b.Name == picked);
                FocusWad(wad);

                var play = new TaskDialogButton(Strings.RandomPlayButton);
                var another = new TaskDialogButton(Strings.RandomAnotherButton) { Enabled = wads.Count > 1 };
                var answer = TaskDialog.ShowDialog(this, new TaskDialogPage
                {
                    Caption = Strings.MenuPlayRandom,
                    Heading = picked,
                    Text = Strings.RandomQuestion,
                    AllowCancel = true,
                    Buttons = { play, another, new TaskDialogButton(Strings.CancelButton) },
                    DefaultButton = play
                });

                if (answer == another)
                    continue;

                if (answer == play)
                    Boton_Click(wad, EventArgs.Empty);

                return;
            }
        }
    }
}
