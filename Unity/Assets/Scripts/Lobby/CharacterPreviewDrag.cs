using UnityEngine;
using UnityEngine.EventSystems;

namespace CorruptStateRP.Lobby
{
    public sealed class CharacterPreviewDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Transform Target { get; set; }
        const float RotationSpeed = .42f;
        public void OnPointerDown(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData)
        {
            if (Target == null || eventData == null) return;
            Target.Rotate(Vector3.up, -eventData.delta.x * RotationSpeed, Space.World);
        }
        public void RotateBy(float degrees)
        {
            if (Target != null) Target.Rotate(Vector3.up, degrees, Space.World);
        }
    }
}