using UnityEngine;
using UnityEngine.InputSystem;
namespace VintageSecretRoom
{
    public sealed class MagnifyingGlassInspection : MonoBehaviour
    {
        public RectTransform page, lens, readableText;
        public Vector2 inscriptionAnchor;
        public FrozenTimePuzzle puzzle;
        public bool LensActive { get; private set; }
        public void Activate()
        {
            if (!puzzle.HasMagnifier || puzzle.session.IsTransitioning) return;
            LensActive = true; lens.gameObject.SetActive(true);
            puzzle.MarkClueRead();
        }
        public void MoveLens(Vector2 position)
        {
            if (!LensActive) return;
            float radius = lens.rect.width * .5f;
            position.x = Mathf.Clamp(position.x, -page.rect.width * .5f + radius, page.rect.width * .5f - radius);
            position.y = Mathf.Clamp(position.y, -page.rect.height * .5f + radius + 75, page.rect.height * .5f - radius - 80);
            lens.anchoredPosition = position; readableText.anchoredPosition = inscriptionAnchor - position;
        }
        void Update()
        {
            if (!LensActive || Mouse.current == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(page, Mouse.current.position.ReadValue(), null, out var p)) MoveLens(p);
        }
    }
}
