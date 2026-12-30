// AI: SavePreview captures a small gameplay JPEG and decodes optional previews for the save browser.
using System;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

internal sealed class SavePreview
{
    private const int _maxEdge = 640;

    private readonly Image _thumb;
    private readonly string _jpeg;
    private bool _decoded;

    public SavePreview(Image thumb, string jpeg)
    {
        _thumb = thumb;
        _jpeg = jpeg;
    }

    public Texture Texture => _thumb.image;

    // AI: Only visible rows and the selected row need a GPU texture.
    public void UpdateVisibility(Rect viewport, Button selected)
    {
        if (_thumb.parent != selected && !viewport.Overlaps(_thumb.worldBound))
        {
            Release();
            return;
        }
        if (!_decoded)
        {
            _thumb.image = Decode(_jpeg);
            _decoded = true;
        }
    }

    public void Release()
    {
        if (_thumb.image)
        {
            Object.Destroy(_thumb.image);
            _thumb.image = null;
            _decoded = false;
        }
    }

    public static string Capture()
    {
        var previous = RenderTexture.active;
        Texture2D frame = null;
        Texture2D preview = null;
        RenderTexture scaled = null;
        try
        {
            frame = ScreenCapture.CaptureScreenshotAsTexture();
            if (!frame)
            {
                return null;
            }

            float scale = Mathf.Min(1f, (float)_maxEdge / Mathf.Max(frame.width, frame.height));
            int width = Mathf.Max(1, Mathf.RoundToInt(frame.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(frame.height * scale));
            scaled = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(frame, scaled);
            RenderTexture.active = scaled;
            preview = new Texture2D(width, height, TextureFormat.RGB24, false);
            preview.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            return Convert.ToBase64String(preview.EncodeToJPG(80));
        }
        catch (Exception error)
        {
            Debug.LogWarning($"[Saves] Could not capture a preview. {error.Message}");
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            if (scaled)
            {
                RenderTexture.ReleaseTemporary(scaled);
            }
            Object.Destroy(frame);
            Object.Destroy(preview);
        }
    }

    private static Texture2D Decode(string jpeg)
    {
        if (string.IsNullOrEmpty(jpeg) || jpeg.Length > 1024 * 1024)
        {
            return null;
        }

        Texture2D texture = null;
        try
        {
            byte[] bytes = Convert.FromBase64String(jpeg);
            if (bytes.Length < 4 || bytes[0] != 0xff || bytes[1] != 0xd8)
            {
                return null;
            }

            texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (texture.LoadImage(bytes, true))
            {
                return texture;
            }
        }
        catch (Exception error)
        {
            Debug.LogWarning($"[Saves] Could not display a preview. {error.Message}");
        }
        Object.Destroy(texture);
        return null;
    }
}
