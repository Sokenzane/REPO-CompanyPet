using System;
using System.Collections.Generic;
using static CompanyPet.DevCommand;
using static CompanyPet.Lang;

namespace CompanyPet
{
    // The same commands, for the Dev Menu's F9 window. Team money is in its general tools.
    internal sealed partial class DevMenu
    {
        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Place() => !Manager.InPlace || !PlayerAvatar.instance ? T("Only in a level or the shop.", "Seulement dans un niveau ou au magasin.")
                : !Manager.Host ? T("Host only.", "Hôte seulement.")
                : !Manager.Playing || Manager.Instance.S.Id == 0 ? T("Wait a moment.", "Attends un instant.") : null;
            string Owned() => Place() ?? (Manager.Instance.S.Owned ? null : T("No dog in this run.", "Pas de chien dans cette partie."));
            string Dog() => Owned() ?? (Manager.Instance.S.Works ? null : T("The dog is out of order.", "Le chien est hors service."));
            string Level(Func<string> first) => first() ?? (Manager.InShop ? T("Not in the shop.", "Pas au magasin.") : null);
            string LevelDog() => Level(Dog);
            string Do(int row)
            {
                choice = row;
                result = Run(Manager.Instance) ? Label(row) : T("Not possible right now", "Impossible pour le moment");
                Plugin.Log.LogInfo("[Dev] " + result);
                return result;
            }
            Dictionary<string, object> Line(string id, string category, int row, Func<string> blocked) =>
                Make(id, category, () => Label(row), () => Do(row), blocked: blocked);

            yield return Line("come", Moves, 1, Dog);
            yield return Line("kibble", DevCommand.Items, 7, Place);
            yield return Line("carry", DevCommand.Items, 8, () => Level(Place));
            yield return Line("whistle", Actions, 9, Dog);
            yield return Line("dig", Actions, 3, LevelDog);
            yield return Line("bite", Actions, 4, LevelDog);
            yield return Line("castle", Actions, 13, () => LevelDog() ?? (Castle.Here ? null : T("Bouncy Castle is not installed.", "Bouncy Castle n'est pas installé.")));
            yield return Line("fright", Actions, 5, LevelDog);
            yield return Line("break", Actions, 6, LevelDog);
            yield return Make("hunger", Settings, () => Label(2), null, () => Place() == null && Manager.Instance.S.Owned ? $"{Manager.Instance.S.Food}/{Manager.Instance.S.Full}" : "-",
                step => Manager.Instance.Feed(step * 20), null, Dog);
            yield return Make("age", Settings, () => Label(12), null, () => Place() == null && Manager.Instance.S.Owned ? AgeName(Manager.Instance.S.Age) : "-",
                step => Manager.Instance.Turn(Manager.Instance.S.Age + step), null, Dog);
            yield return Line("ripen", Settings, 14, Owned);
            yield return Line("starve", Settings, 10, () => Level(Owned));
            yield return Line("new", Settings, 0, Place);
            yield return Line("remove", Settings, 11, Owned);
        }
    }
}
