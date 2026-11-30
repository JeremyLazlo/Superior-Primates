using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class SpriteMuzzle : MonoBehaviour
{
    [Tooltip("Center of the hip-fire flash, in source sprite pixels from the top left.")]
    [SerializeField] private Vector2 hipMuzzlePixel = new Vector2(18.5f, 27.5f);
    [Tooltip("Center of the aimed flash, in source sprite pixels from the top left.")]
    [SerializeField] private Vector2 aimedMuzzlePixel = new Vector2(33f, 13.5f);
    [Tooltip("Distance in front of the camera at which the tracer starts.")]
    [SerializeField, Min(0.01f)] private float projectionDepth = 0.45f;

    private Image view;

    private void Awake()
    {
        view = GetComponent<Image>();
    }

    public Vector3 GetTrailStart(Camera playerCamera, bool aiming, Vector3 destination)
    {
        Sprite sprite = view.overrideSprite;
        if (sprite == null || view.canvas == null)
            return playerCamera.transform.position;

        Rect rect = view.GetPixelAdjustedRect();
        Vector2 spriteSize = sprite.rect.size;
        if (view.preserveAspect)
        {
            float scale = Mathf.Min(rect.width / spriteSize.x, rect.height / spriteSize.y);
            Vector2 drawnSize = spriteSize * scale;
            rect.position += Vector2.Scale(rect.size - drawnSize, view.rectTransform.pivot);
            rect.size = drawnSize;
        }

        Vector2 pixel = aiming ? aimedMuzzlePixel : hipMuzzlePixel;
        Vector2 uv = new Vector2(pixel.x / spriteSize.x, 1f - pixel.y / spriteSize.y);
        Vector3 pointOnImage = view.rectTransform.TransformPoint(Rect.NormalizedToPoint(rect, uv));
        Canvas canvas = view.canvas.rootCanvas;
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvasCamera, pointOnImage);

        // Keep the origin on the camera side even when standing against a wall.
        float hitDepth = Vector3.Dot(destination - playerCamera.transform.position, playerCamera.transform.forward);
        float depth = Mathf.Min(Mathf.Max(projectionDepth, playerCamera.nearClipPlane + 0.001f), hitDepth * 0.9f);
        return playerCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
    }
}
