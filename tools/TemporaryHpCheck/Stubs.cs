// Stand-ins for the game and framework. The hooks themselves are linked from src.
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace MegaCrit.Sts2.Core.Entities.Creatures
{
    public class Creature {}
    public enum DamagePreviewTiming { None, Immediate, Poison }
}
namespace MegaCrit.Sts2.Core.Entities.Powers
{
    public enum PowerType { Buff }
    public enum PowerStackType { Counter }
}
namespace MegaCrit.Sts2.Core.ValueProps { public enum ValueProp { Move, Unblockable } }
namespace MegaCrit.Sts2.Core.Models { public class CardModel {} }
namespace MegaCrit.Sts2.Core.GameActions.Multiplayer { public class ThrowingPlayerChoiceContext {} }
namespace STS2RitsuLib.Interop.AutoRegistration { public class RegisterPowerAttribute : Attribute {} }
namespace STS2RitsuLib.Scaffolding.Content
{
    public record PowerAssetProfile(string IconPath, string BigIconPath);
    public abstract class ModPowerTemplate
    {
        public Creature Owner { get; } = new();
        public int Amount { get; set; }
        public int Flashes { get; private set; }
        private object? _state;
        protected abstract object InitInternalData();
        protected T GetInternalData<T>() => (T)(_state ??= InitInternalData());
        protected void Flash() => Flashes++;
        public abstract PowerType Type { get; }
        public abstract PowerStackType StackType { get; }
        public abstract bool AllowNegative { get; }
        public abstract PowerAssetProfile AssetProfile { get; }
        public abstract decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount,
            ValueProp props, Creature? dealer, MegaCrit.Sts2.Core.Models.CardModel? cardSource,
            DamagePreviewTiming timing);
        public abstract Task AfterModifyingHpLostAfterOsty();
    }
}
namespace MegaCrit.Sts2.Core.Commands
{
    public static class PowerCmd
    {
        public static Task ModifyAmount(object context, ModPowerTemplate power, decimal delta,
            Creature owner, object? source)
        {
            power.Amount += (int)delta;
            return Task.CompletedTask;
        }
    }
}
