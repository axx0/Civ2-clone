using System.Numerics;
using Civ2engine;
using Civ2engine.Advances;
using Civ2engine.IO;
using Model;
using Model.Controls;
using Model.Core.Advances;
using Raylib_CSharp.Colors;
using Raylib_CSharp.Rendering;
using Raylib_CSharp.Transformations;
using RaylibUI.BasicTypes;
using RaylibUI.RunGame.GameControls.Civilopedia;

namespace RaylibUI.RunGame.GameControls.Advisors;

public class ScienceAdvisorWindow : AdvisorWindow
{
    // The research box (frame) and the room under it for the "Discoveries Every" line, in pixels
    private const int BoxTop = 71;
    private const int BoxHeight = 51;
    private const int LineStep = 27;

    // The list of known advances shows 8 rows of 3 columns (24 advances); from the 25th advance on, a scrollbar
    // at the bottom of the list scrolls it sideways
    private const int ListRows = 8;
    private const int ListColumns = 3;

    public ScienceAdvisorWindow(GameScreen gameScreen)
        : base(gameScreen, "scienceAdvisor", Labels.For(LabelIndex.SCIENCEADVISOR))
    {
        if (Civ.ReseachingAdvance != -1)
        {
            var advance = Game.Rules.Advances[Civ.ReseachingAdvance];
            Controls.Add(new AdvisorsHeaderLabel(this, $"{Labels.For(LabelIndex.Researching)}: {advance.Name}")
            { Location = new(LayoutPadding.Left, LastHeaderLabel!.Location.Y + LineStep), Width = InnerWidth });
        }

        // Below the research box; the list of advances starts under it
        if (Civ.ReseachingAdvance != -1)
        {
            var turns = AdvanceFunctions.TurnsPerDiscovery(Game, Civ);
            Controls.Add(new AdvisorsHeaderLabel(this,
                $"{Labels.For(LabelIndex.DiscoveriesEvery)} {(turns > 0 ? turns.ToString() : "??")} {Labels.For(LabelIndex.Turns)}")
            { Location = new(LayoutPadding.Left, LayoutPadding.Top + BoxTop + BoxHeight + 2), Width = InnerWidth });
        }

        List<ListboxGroup> groups = [];
        List<Advance> knownAdvances = [];
        var allAdvances = Game.Rules.Advances;
        for (var i = 0; i < allAdvances.Length; i++)
        {
            if (!Civ.Advances[i]) continue;

            var advance = allAdvances[i];
            var icon = Active.PicSources["advanceCategories"][5 * advance.Epoch + advance.KnowledgeCategory];
            var group = new ListboxGroup()
            {
                Elements = [new ListboxGroupElement { Icon = icon },
                            new ListboxGroupElement { Text = advance.Name, VerticalAlignment = VerticalAlignment.Center },
                            ],
                Height = 22
            };
            groups.Add(group);
            knownAdvances.Add(advance);
        }

        var listbox = new Listbox(this)
        {
            Width = 596,
            Location = new(LayoutPadding.Left + 2, LayoutPadding.Top + 130 + LineStep),
            Rows = ListRows,    // no Height: the list takes the height of its rows plus the scrollbar
            Columns = ListColumns,
            VerticalScrollbar = false,
            Selectable = false,
            Looks = new ListboxLooks()
            {
                FontSize = 16,
                TextColorFront = Color.White,
                TextColorShadow = new Color(67, 67, 67, 255)
            },
            Groups = groups
        };
        listbox.ItemSelected += (_, i) =>
        {
            var id = CivilopediaWindow.IdOfAdvance(Game.Rules, knownAdvances[i.Index]);
            if (id < 0) return;
            GameScreen.ShowDialog(new CivilopediaWindow(GameScreen,
                new(CivilopediaInfoType.Advances, CivilopediaWindowType.Info, id)));
        };
        Controls.Add(listbox);

        AddButton(Labels.For(LabelIndex.Goal), () => { });
        AddButton(Labels.For(LabelIndex.Close));
    }

    public override void Draw(bool pulse)
    {
        base.Draw(pulse);

        var frame = new Rectangle(Location.X + 2 + LayoutPadding.Left, Location.Y + BoxTop + LayoutPadding.Top,
            Width - 4 - PaddingSide, BoxHeight);
        Graphics.DrawRectangleLinesEx(frame, 2f, Color.White);

        DrawResearchProgress(frame);
    }

    // Icon position inside the frame, and the edge gap, in pixels
    private const int IconLeft = 2;
    private const int IconTop = 29;
    private const int IconEdgeGap = 2;
    private const float MaxIconSpacing = 14f;

    private void DrawResearchProgress(Rectangle frame)
    {
        var count = Civ.ReseachingAdvance == -1 ? 0 : Civ.Science;
        if (count <= 0) return;

        var texture = TextureCache.GetImage(Active.PicSources["science,large"][0]);
        var room = frame.Width - IconLeft - IconEdgeGap - texture.Width;
        var total = Math.Max(count, AdvanceFunctions.CalculateScienceCost(Game, Civ));
        var spacing = total <= 1 ? MaxIconSpacing : Math.Min(MaxIconSpacing, room / (float)(total - 1));
        for (var i = 0; i < count; i++)
        {
            Graphics.DrawTextureEx(texture,
                new Vector2(frame.X + IconLeft + (float)Math.Round(i * spacing), frame.Y + IconTop), 0, 1f, Color.White);
        }
    }
}
