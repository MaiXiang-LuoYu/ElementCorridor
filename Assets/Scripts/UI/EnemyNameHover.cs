using UnityEngine;
using UnityEngine.EventSystems;

namespace ElementCorridor
{
    public class EnemyNameHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        EnemyView _owner;

        public void Init(EnemyView owner)
        {
            _owner = owner;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_owner != null) _owner.OnNamePointerEnter();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_owner != null) _owner.OnNamePointerExit();
        }
    }
}
