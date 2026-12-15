using System.Reflection;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using GuZhenRen.Acts;
using GuZhenRen.Encounters;
using GuZhenRen.Patches;

// Standalone process: exercise the built mod and the game's actual room/map types
// without initializing graphics, opening a player profile or modifying saves.
foreach (var type in typeof(Glory).Assembly.GetTypes()
             .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(EncounterModel)))
             .Append(typeof(LongGongEncounter)).Append(typeof(Glory)))
    ModelDb.Inject(type);

var first = ModelDb.Encounter<TestSubjectBoss>();
var queen = ModelDb.Encounter<QueenBoss>();
var dragon = ModelDb.Encounter<LongGongEncounter>();
var seen = new HashSet<ModelId>();
for (var seed = 0; seed < 32; seed++)
{
    var second = Check(seed, 10, true, first);
    Require(second != null && second != first.Id, "Missing or duplicate second boss");
    seen.Add(second!);
    Require(second == Check(seed, 10, true, first), "Same seed produced different bosses");
    Check(seed, 10, true, queen);
    Check(seed, 10, true, ModelDb.Encounter<AeonglassBoss>());
}
Require(seen.Count == 2, "Both alternatives should be reachable");
Check(1, 9, true, first);
Check(1, 10, false, first);
Check(1, 10, false, first, queen);
Check(1, 10, true, first, queen);
Console.WriteLine("PASS A10, A9, Heaven off, existing boss, deterministic rolls, maps and saves");

ModelId? Check(int seed, int level, bool heaven, EncounterModel boss, EncounterModel? existing = null)
{
    var third = ModelDb.Act<Glory>().ToMutable();
    var fourth = new GuZhenRenFinalAct().ToMutable();
    third.SetRooms(new RoomSet { Boss = boss, SecondBoss = existing });
    fourth.SetRooms(new RoomSet { Boss = dragon });
    var acts = new List<ActModel> { new Overgrowth(), new Hive(), third };
    if (heaven) acts.Add(fourth);
    var state = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
    Set(state, "Acts", acts);
    Set(state, "Rng", new RunRngSet($"issue5-{seed}"));
    var manager = RunManager.Instance;
    Set(manager, "State", state);
    Set(manager, "AscensionManager", new AscensionManager(GameMode.Standard, level));
    var control = new RunRngSet($"issue5-{seed}");
    var expected = existing;
    if (heaven && level == 10 && existing == null)
        expected = control.UpFront.NextItem(third.AllBossEncounters.Where(e => e.Id != boss.Id));

    Act4Patch.RestoreActThreeDoubleBoss(manager);
    Act4Patch.RestoreActThreeDoubleBoss(manager);
    Require(state.Rng.UpFront.NextInt(1000000) == control.UpFront.NextInt(1000000), "Extra RNG draw");
    Require(fourth.BossEncounter == dragon && !fourth.HasSecondBoss, "Heaven changed");
    Require(third.BossEncounter == boss && third.SecondBossEncounter == expected, "Wrong boss selection");
    var saved = third.ToSave();
    Require(saved.SerializableRooms.SecondBossId == expected?.Id, "Wrong saved second boss");
    var loaded = ActModel.FromSave(saved);
    var firstRoom = new CombatRoom(loaded.PullNextEncounter(RoomType.Boss).ToMutable(), null);
    Require(firstRoom.Encounter.Id == boss.Id, "Wrong first boss");
    var map = new StandardActMap(new Rng((ulong)seed), loaded, false, false, loaded.HasSecondBoss);
    if (expected == null)
    {
        Require(map.SecondBossMapPoint == null, "Unexpected second node");
        return null;
    }
    Require(map.SecondBossMapPoint?.PointType == MapPointType.Boss &&
        map.BossMapPoint.Children.Contains(map.SecondBossMapPoint), "Boss nodes disconnected");
    loaded.MarkRoomVisited(RoomType.Boss);
    var resumed = ActModel.FromSave(loaded.ToSave());
    var secondRoom = new CombatRoom(resumed.PullNextEncounter(RoomType.Boss).ToMutable(), null);
    Require(secondRoom.Encounter.Id == expected.Id, "Wrong second boss after resume");
    return resumed.SecondBossEncounter?.Id;
}

static void Require(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

static void Set<T>(T obj, string name, object value) =>
    typeof(T).GetField($"<{name}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(obj, value);
