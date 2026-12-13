using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Makes the screen behind a pop-up blurry. When the pop-up opens, it takes one screenshot
/// at the end of that frame (the pop-up is still fully transparent then, so it is not in the
/// picture), shrinks it to half size a few times, and shows the tiny picture stretched back
/// to full screen. Shrinking throws away the fine detail, and the smooth (bilinear)
/// stretching turns what is left into a soft blur. No blur shader is needed, and it costs
/// nothing after the first frame because the picture never changes while the pop-up is open.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class BackdropBlur : MonoBehaviour
{
    [Tooltip("How many times the screenshot is halved. 4 = 1/16 size: very soft.")]
    [SerializeField, Range(1, 6)] private int halvings = 4;

    private RawImage image;
    private RenderTexture blurred;

    private void Awake()
    {
        image = GetComponent<RawImage>();
        image.raycastTarget = false; // the dim on top catches the taps
    }

    private void OnEnable()
    {
        image.enabled = false; // nothing to show until the screenshot is ready
        StartCoroutine(CaptureAndBlur());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Release();
    }

    private IEnumerator CaptureAndBlur()
    {
        // Wait until the frame is fully drawn, or the screenshot would be empty.
        yield return new WaitForEndOfFrame();

        Texture2D raw = ScreenCapture.CaptureScreenshotAsTexture();
        // The project uses Linear colour. Copy the pixels into a texture marked sRGB
        // (linear: false), so Unity reads the screenshot's colours correctly; otherwise the
        // blurred picture comes out washed-out and too bright.
        var shot = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, false, false);
        shot.SetPixels32(raw.GetPixels32());
        shot.Apply(false);
        Destroy(raw);
        int width = shot.width, height = shot.height;
        Texture current = shot;
        RenderTexture previous = null;
        for (int i = 0; i < halvings; i++)
        {
            width = Mathf.Max(1, width / 2);
            height = Mathf.Max(1, height / 2);
            RenderTexture smaller = RenderTexture.GetTemporary(width, height, 0);
            smaller.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, smaller); // copies while shrinking: each pixel averages 4
            if (previous != null) RenderTexture.ReleaseTemporary(previous);
            previous = smaller;
            current = smaller;
        }
        Destroy(shot); // the full-size screenshot is not needed any more

        Release();
        blurred = new RenderTexture(width, height, 0) { filterMode = FilterMode.Bilinear };
        Graphics.Blit(current, blurred);
        if (previous != null) RenderTexture.ReleaseTemporary(previous);

        image.texture = blurred;
        image.enabled = true;
    }

    /// <summary>Frees the blurred picture's memory (it is made again next time).</summary>
    private void Release()
    {
        if (image != null) image.texture = null;
        if (blurred == null) return;
        blurred.Release();
        Destroy(blurred);
        blurred = null;
    }
}
