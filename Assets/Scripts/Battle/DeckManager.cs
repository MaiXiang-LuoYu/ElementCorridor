// ============================================================
// DeckManager.cs —— 卡池 / 手牌，对应 G.deck、G.hand、drawHand
// 每回合从整个卡池复制、洗牌、抽 N 张（不放回）；无弃牌堆。
// ============================================================
using System.Collections.Generic;
using System.Text;

namespace ElementCorridor
{
    public class DeckManager
    {
        public List<CardData> deck = new List<CardData>();   // 卡池（本局）
        public List<CardData> hand = new List<CardData>();   // 当前手牌
        int _cap;

        public DeckManager(int cap)
        {
            _cap = cap;
        }

        public int Count()
        {
            return deck.Count;
        }

        public bool IsFull()
        {
            return deck.Count >= _cap;
        }

        public void ResetDeck(IEnumerable<CardData> startCards)
        {
            deck.Clear();
            hand.Clear();
            deck.AddRange(startCards);
        }

        /// <summary>向卡池加入一张卡，受上限约束；成功返回 true。</summary>
        public bool AddToDeck(CardData card)
        {
            if (IsFull() || card == null) return false;
            deck.Add(card);
            return true;
        }

        /// <summary>每回合抽牌：复制卡池→洗牌→取前 N 张。</summary>
        public void DrawHand(Rng rng, int drawCount)
        {
            hand.Clear();
            var pool = new List<CardData>(deck);
            Shuffle(pool, rng);
            int n = System.Math.Min(drawCount, pool.Count);
            for (int i = 0; i < n; i++) hand.Add(pool[i]);
        }

        public void RemoveFromHand(CardData card)
        {
            hand.Remove(card);
        }

        static void Shuffle(List<CardData> list, Rng rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>卡池文字清单（用于卡牌背包）。</summary>
        public string DeckText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"卡池 {deck.Count}/{_cap}");
            for (int i = 0; i < deck.Count; i++)
            {
                sb.AppendLine($"{i + 1}. {deck[i].cardName}");
            }
            return sb.ToString();
        }
    }
}
