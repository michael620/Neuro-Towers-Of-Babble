using SticksAndStones.Game;
using UnityEngine;

namespace NeuroTowersOfBabble.Game;

/// <summary>Brings a world point into view by panning, keeping the zoom.</summary>
internal static class CameraPan
{
    // Keeps points under the HUD along the screen edges from counting as visible.
    private const float EdgeMargin = 0.12f;

    public static void ShowPoint(GameController gc, Vector3 world)
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        var vp = cam.WorldToViewportPoint(world);
        if (vp.x >= EdgeMargin && vp.x <= 1 - EdgeMargin && vp.y >= EdgeMargin && vp.y <= 1 - EdgeMargin) return;

        // DeckPanCamera takes a screen-pixel delta and clamps the camera to the map, like the player's own panning.
        var rect = cam.pixelRect;
        gc.DeckPanCamera(new Vector2((vp.x - 0.5f) * rect.width, (vp.y - 0.5f) * rect.height));
    }
}
