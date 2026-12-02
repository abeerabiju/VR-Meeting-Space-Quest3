using UnityEngine;

[RequireComponent(typeof(Renderer))]
[RequireComponent(typeof(Collider))]
public class WhiteboardCanvas : MonoBehaviour
{
    [Header("Resolution")]
    [SerializeField] private int _textureWidth = 2048;
    [SerializeField] private int _textureHeight = 1024;
    [SerializeField] private Color _clearColor = new Color(0.96f, 0.96f, 0.96f, 1f);

    [Header("Audio Feedback")]
    [SerializeField] private AudioSource _audioSource;

    private RenderTexture _renderTexture;
    private Material _drawMaterial;
    private Renderer _renderer;

    public RenderTexture CanvasTexture => _renderTexture;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        InitCanvas();
    }

    private void InitCanvas()
    {
        if (_renderTexture != null)
        {
            _renderTexture.Release();
        }

        _renderTexture = new RenderTexture(_textureWidth, _textureHeight, 0, RenderTextureFormat.ARGB32);
        _renderTexture.filterMode = FilterMode.Bilinear;
        _renderTexture.wrapMode = TextureWrapMode.Clamp;
        _renderTexture.Create();

        // Shader for GL drawing in RenderTexture
        Shader unlitShader = Shader.Find("Hidden/Internal-Colored");
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
        if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Unlit");

        _drawMaterial = new Material(unlitShader);
        _drawMaterial.hideFlags = HideFlags.HideAndDontSave;
        _drawMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _drawMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _drawMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        _drawMaterial.SetInt("_ZWrite", 0);

        // Apply texture to whiteboard material
        Material mat = _renderer.material;
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", _renderTexture);
        }
        else
        {
            mat.mainTexture = _renderTexture;
        }

        Clear();
    }

    public void Clear()
    {
        if (_renderTexture == null) return;

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = _renderTexture;
        GL.Clear(true, true, _clearColor);
        RenderTexture.active = prev;
    }

    private void Update()
    {
        CheckKeyboardClearInput();
    }

    private void CheckKeyboardClearInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.cKey.wasPressedThisFrame ||
                kb.deleteKey.wasPressedThisFrame ||
                kb.backspaceKey.wasPressedThisFrame)
            {
                Clear();
                return;
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            if (Input.GetKeyDown(KeyCode.C) ||
                Input.GetKeyDown(KeyCode.Delete) ||
                Input.GetKeyDown(KeyCode.Backspace))
            {
                Clear();
            }
        }
        catch { }
#endif
    }

    public void DrawCircle(Vector2 uv, Color color, float radius = 0.008f)
    {
        if (_renderTexture == null || _drawMaterial == null) return;

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = _renderTexture;

        GL.PushMatrix();
        GL.LoadOrtho();

        _drawMaterial.SetPass(0);

        // Aspect ratio correction so brush stays circular on rectangular canvas
        float aspect = (float)_textureWidth / _textureHeight;
        float rx = radius;
        float ry = radius * aspect;
        int segments = 16;

        GL.Begin(GL.TRIANGLES);
        GL.Color(color);

        for (int i = 0; i < segments; i++)
        {
            float a1 = i * (Mathf.PI * 2f / segments);
            float a2 = (i + 1) * (Mathf.PI * 2f / segments);

            GL.Vertex3(uv.x, uv.y, 0);
            GL.Vertex3(uv.x + Mathf.Cos(a1) * rx, uv.y + Mathf.Sin(a1) * ry, 0);
            GL.Vertex3(uv.x + Mathf.Cos(a2) * rx, uv.y + Mathf.Sin(a2) * ry, 0);
        }

        GL.End();
        GL.PopMatrix();

        RenderTexture.active = prev;
    }

    public void DrawLine(Vector2 startUV, Vector2 endUV, Color color, float radius = 0.008f)
    {
        if (_renderTexture == null || _drawMaterial == null) return;

        float dist = Vector2.Distance(startUV, endUV);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (radius * 0.35f)));

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = _renderTexture;

        GL.PushMatrix();
        GL.LoadOrtho();

        _drawMaterial.SetPass(0);

        float aspect = (float)_textureWidth / _textureHeight;
        float rx = radius;
        float ry = radius * aspect;
        int segments = 12;

        GL.Begin(GL.TRIANGLES);
        GL.Color(color);

        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps;
            Vector2 uv = Vector2.Lerp(startUV, endUV, t);

            for (int i = 0; i < segments; i++)
            {
                float a1 = i * (Mathf.PI * 2f / segments);
                float a2 = (i + 1) * (Mathf.PI * 2f / segments);

                GL.Vertex3(uv.x, uv.y, 0);
                GL.Vertex3(uv.x + Mathf.Cos(a1) * rx, uv.y + Mathf.Sin(a1) * ry, 0);
                GL.Vertex3(uv.x + Mathf.Cos(a2) * rx, uv.y + Mathf.Sin(a2) * ry, 0);
            }
        }

        GL.End();
        GL.PopMatrix();

        RenderTexture.active = prev;
    }

    private void OnDestroy()
    {
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
        }
        if (_drawMaterial != null)
        {
            Destroy(_drawMaterial);
        }
    }
}
