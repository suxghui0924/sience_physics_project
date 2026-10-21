using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.UserInterface
{
    // Attach to the masked Context, not to the moving stripe graphic.
    public sealed class LaneScroll : MonoBehaviour
    {
        [SerializeField] private RectTransform stripe;
        [SerializeField, Min(0.05f)] private float fastLoopSeconds = 0.35f;
        [SerializeField, Min(0.1f)] private float slowLoopSeconds = 8f;
        [SerializeField, Min(0)] private int fastLoops = 2;
        private readonly List<RectTransform> tiles = new List<RectTransform>();
        private float elapsed;
        private Vector2 origin;
        private float width;
        private void Awake()
        {
            Canvas.ForceUpdateCanvases();
            origin = stripe.anchoredPosition;
            width = Mathf.Max(1, stripe.rect.width * Mathf.Abs(stripe.localScale.x));
            tiles.Add(stripe);
            int count = Mathf.CeilToInt(((RectTransform)transform).rect.width / width) + 3;
            for (int i = 1; i < count; i++)
            {
                var tile = Instantiate(stripe, transform);
                tile.name = "Lane Tile " + i;
                if (tile.TryGetComponent<Graphic>(out var graphic)) graphic.raycastTarget = false;
                tiles.Add(tile);
            }
        }
        private void OnEnable() { elapsed = 0; PositionTiles(); }
        private void Update() { elapsed += Time.unscaledDeltaTime; PositionTiles(); }
        private void PositionTiles()
        {
            float fastDuration = fastLoops * fastLoopSeconds;
            float cycles = elapsed < fastDuration ? elapsed / fastLoopSeconds : fastLoops + (elapsed - fastDuration) / slowLoopSeconds;
            float offset = Mathf.Repeat(cycles, 1) * width;
            for (int i = 0; i < tiles.Count; i++) tiles[i].anchoredPosition = origin + Vector2.right * ((i - 1) * width - offset);
        }
        private void OnDisable()
        {
            if (stripe != null && tiles.Count > 0) stripe.anchoredPosition = origin;
        }
    }
}
