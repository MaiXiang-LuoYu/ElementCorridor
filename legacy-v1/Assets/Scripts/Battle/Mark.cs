// ============================================================
// Mark.cs —— 印记运行时，对应 HTML 中 enemy.marks[el]
// ============================================================
using System;

namespace ElementCorridor
{
    [Serializable]
    public class Mark
    {
        public ElementType element;
        public int turns = ElementMeta.MarkDurationTurns;
        public int stacks = 1;

        public Mark(ElementType element)
        {
            this.element = element;
            turns = ElementMeta.MarkDurationTurns;
            stacks = 1;
        }
    }
}
