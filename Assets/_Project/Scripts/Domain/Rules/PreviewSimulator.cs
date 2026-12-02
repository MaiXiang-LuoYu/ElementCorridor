// ============================================================
// PreviewSimulator.cs -- Zero-Drift Live Hover Preview
// Clones BattleState and dry-runs PlayCardCommand on BattleEngine,
// guaranteeing 100% match between preview UI and actual execution!
// ============================================================
using System.Collections.Generic;

namespace ElementCorridor.Domain
{
    public sealed class EnemyPreviewDelta
    {
        public int EnemyId;
        public int HpLoss;
        public int ArmorLoss;
        public bool IsLethal;
        public int FromZone;
        public int ToZone;
        public bool WillDisruptIntent;
        public string NewIntentLabel;
    }

    public sealed class PlayPreview
    {
        public bool IsValid;
        public string InvalidReason;
        public int PlayerWardDelta;
        public int PlayerHpDelta;
        public int PlayerApDelta;
        public ResonanceType TriggeredResonance;
        public List<string> TriggeredReactions = new List<string>();
        public List<EnemyPreviewDelta> EnemyDeltas = new List<EnemyPreviewDelta>();
    }

    public sealed class PreviewSimulator
    {
        private readonly IGameCatalog _catalog;

        public PreviewSimulator(IGameCatalog catalog)
        {
            _catalog = catalog;
        }

        public PlayPreview SimulatePlay(BattleState currentState, PlayCardCommand cmd)
        {
            var preview = new PlayPreview();
            if (currentState == null)
            {
                preview.IsValid = false;
                preview.InvalidReason = "No battle state";
                return preview;
            }

            BattleState clone = currentState.Clone();
            var simEngine = new BattleEngine(_catalog);
            simEngine.LoadState(clone);

            CommandResult res = simEngine.Execute(cmd);
            if (!res.Success)
            {
                preview.IsValid = false;
                preview.InvalidReason = res.FailureReason;
                return preview;
            }

            preview.IsValid = true;
            preview.PlayerWardDelta = clone.Player.WardAmount - currentState.Player.WardAmount;
            preview.PlayerHpDelta = clone.Player.Hp - currentState.Player.Hp;
            preview.PlayerApDelta = clone.Player.Ap - currentState.Player.Ap;

            for (int i = 0; i < res.Events.Count; i++)
            {
                IBattleEvent evt = res.Events[i];
                if (evt is ChemistryTriggeredEvent)
                {
                    preview.TriggeredReactions.Add(((ChemistryTriggeredEvent)evt).ReactionKey);
                }
                else if (evt is ClashEvent)
                {
                    preview.TriggeredReactions.Add(((ClashEvent)evt).ClashKey);
                }
                else if (evt is ConductionEvent)
                {
                    preview.TriggeredReactions.Add("传导");
                }
                else if (evt is EchoResonanceEvent)
                {
                    preview.TriggeredResonance = ((EchoResonanceEvent)evt).Type;
                }
            }

            for (int i = 0; i < currentState.Enemies.Count; i++)
            {
                EnemyInstance before = currentState.Enemies[i];
                if (!before.IsAlive) continue;
                EnemyInstance after = clone.FindEnemy(before.RuntimeId);
                if (after == null) continue;

                int hpLoss = before.Hp - after.Hp;
                int armorLoss = before.Armor - after.Armor;
                bool moved = before.ZoneIndex != after.ZoneIndex;
                bool disrupted = before.CurrentIntent != null && after.CurrentIntent != null &&
                                 before.CurrentIntent.Kind != after.CurrentIntent.Kind;

                if (hpLoss > 0 || armorLoss > 0 || moved || disrupted || !after.IsAlive)
                {
                    preview.EnemyDeltas.Add(new EnemyPreviewDelta
                    {
                        EnemyId = before.RuntimeId,
                        HpLoss = hpLoss,
                        ArmorLoss = armorLoss,
                        IsLethal = !after.IsAlive,
                        FromZone = before.ZoneIndex,
                        ToZone = after.ZoneIndex,
                        WillDisruptIntent = disrupted,
                        NewIntentLabel = after.CurrentIntent != null ? after.CurrentIntent.Label : ""
                    });
                }
            }

            return preview;
        }
    }
}
