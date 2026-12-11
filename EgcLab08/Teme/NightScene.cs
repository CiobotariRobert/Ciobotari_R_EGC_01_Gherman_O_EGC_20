// Varianta A: o scena de noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

// O piateta noaptea: luna (directionala), 4 felinare (punctiforme) si o lanterna (spot).
public sealed class NightScene : Scene
{
    private const int LampCount = 4;   // la fel ca LAMPS din night.frag

    private const string ToggleLamps = "felinarele: aprinse / stinse";
    private const string ToggleSpot = "lanterna: pornită / oprită";

    private static readonly Vector3 LampColor = new(1.0f, 0.75f, 0.4f);

    private Material _night = null!, _windows = null!;
    private Mesh _cube = null!, _sphere = null!, _cylinder = null!;

    // felinarele
    private readonly Vector3[] _lampPos = new Vector3[LampCount];
    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private readonly Tween[] _lampPower = new Tween[LampCount];
    private bool _lampsOn = true;
    private int _nextLamp = LampCount;   // urmatorul felinar care trebuie schimbat
    private float _lampDelay;

    // lanterna
    private readonly Tween _spotPower = Tween.Float(1.0f, 1.0f, 0.5f, Easing.EaseInOut);
    private bool _spotOn = true;

    private float _time;

    public override string Name => "noaptea";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleSpot };

    public override string Status =>
        $"felinare {_lampPower.Count(t => t.Scalar > 0.5f)}/{LampCount} | lanterna {(_spotOn ? "pornită" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 5.5f, 12.5f);
        CameraTarget = new Vector3(0.0f, 1.2f, 0.0f);

        input.Bind(ToggleLamps, Keys.Space);
        input.Bind(ToggleSpot, Keys.C);

        _night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uKs", 0.0f, 1.0f, 0.3f)
            .Param("uShininess", 1.0f, 128.0f, 16.0f)
            .Param("uMoonStrength", 0.0f, 1.0f, 0.25f)
            .Param("uSpotAngle", 5.0f, 40.0f, 16.0f);
        _night.Uniforms.Set("uEmission", 0.0f);

        // acelasi shader, dar ferestrele au si lumina proprie
        _windows = AddMaterial("ferestre", "phong.vert", "night.frag")
            .Param("uEmission", 0.0f, 1.5f, 0.9f);

        _cube = AddMesh(Shapes.Cube());
        _sphere = AddMesh(Shapes.Sphere(0.5f, 32, 16));
        _cylinder = AddMesh(Shapes.Cylinder(0.5f, 1.0f, 24));
        Mesh ground = AddMesh(Shapes.Quad(40.0f, 30.0f));
        Mesh torus = AddMesh(Shapes.Torus(0.55f, 0.16f, 48, 24));

        SceneObject floor = AddObject("piața", ground, _night);
        floor.Transform.Rotation = new Vector3(-90, 0, 0);
        floor.Tint = new Color4(0.45f, 0.43f, 0.45f, 1.0f);

        // statuia din mijloc
        AddPart("soclu", _cube, null, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 1.0f), new Color4(0.7f, 0.7f, 0.7f, 1.0f));
        SceneObject statue = AddPart("statuie", torus, null, new Vector3(0, 1.5f, 0), Vector3.One, new Color4(0.95f, 0.65f, 0.2f, 1.0f));
        statue.Transform.Rotation = new Vector3(90, 0, 0);
        statue.Spin = new Vector3(0, 30, 0);

        AddHouse(-5.0f, -6.0f, 20, new Vector3(3.0f, 2.6f, 2.5f), new Color4(0.75f, 0.6f, 0.4f, 1.0f));
        AddHouse(-1.0f, -7.0f, 0, new Vector3(3.0f, 4.2f, 2.5f), new Color4(0.85f, 0.45f, 0.3f, 1.0f));
        AddHouse(3.2f, -6.5f, -10, new Vector3(3.0f, 2.6f, 2.5f), new Color4(0.75f, 0.75f, 0.85f, 1.0f));
        AddHouse(7.5f, -3.0f, -50, new Vector3(3.2f, 3.8f, 3.0f), new Color4(0.8f, 0.6f, 0.3f, 1.0f));

        AddTree(-6.0f, 0.5f, 1.0f);
        AddTree(-3.6f, 4.2f, 1.1f);
        AddTree(5.2f, 2.6f, 1.2f);

        AddLamp(0, -3.2f, 1.8f);
        AddLamp(1, -2.8f, -3.2f);
        AddLamp(2, 2.8f, -3.2f);
        AddLamp(3, 3.2f, 1.8f);
    }

    private SceneObject AddPart(string name, Mesh mesh, SceneObject? parent, Vector3 position, Vector3 scale, Color4 color)
    {
        SceneObject obj = AddObject(name, mesh, parent);
        obj.Material = _night;
        obj.Transform.Position = position;
        obj.Transform.Scale = scale;
        obj.Tint = color;
        return obj;
    }

    private void AddHouse(float x, float z, float angle, Vector3 size, Color4 color)
    {
        // parinte gol, ca sa pot muta si roti toata casa
        SceneObject house = AddObject("casă", null);
        house.Transform.Position = new Vector3(x, 0, z);
        house.Transform.Rotation = new Vector3(0, angle, 0);

        float front = size.Z / 2.0f;
        AddPart("pereți", _cube, house, new Vector3(0, size.Y / 2.0f, 0), size, color);
        AddPart("acoperiș", _cube, house, new Vector3(0, size.Y + 0.1f, 0), new Vector3(size.X + 0.3f, 0.2f, size.Z + 0.3f), new Color4(0.35f, 0.2f, 0.18f, 1.0f));
        AddPart("ușă", _cube, house, new Vector3(0, 0.6f, front), new Vector3(0.6f, 1.2f, 0.08f), new Color4(0.3f, 0.2f, 0.12f, 1.0f));

        // cate doua ferestre pe etaj
        for (float y = 1.3f; y < size.Y - 0.5f; y += 1.6f)
        {
            foreach (float side in new[] { -0.3f, 0.3f })
            {
                SceneObject window = AddPart("fereastră", _cube, house, new Vector3(side * size.X, y, front), new Vector3(0.55f, 0.7f, 0.06f), new Color4(1.0f, 0.8f, 0.45f, 1.0f));
                window.Material = _windows;
            }
        }
    }

    private void AddTree(float x, float z, float size)
    {
        AddPart("trunchi", _cylinder, null, new Vector3(x, 0.5f * size, z), new Vector3(0.25f, size, 0.25f), new Color4(0.4f, 0.25f, 0.15f, 1.0f));
        AddPart("coroană", _sphere, null, new Vector3(x, 1.8f * size, z), new Vector3(1.5f, 1.9f, 1.5f) * size, new Color4(0.2f, 0.5f, 0.25f, 1.0f));
    }

    private void AddLamp(int i, float x, float z)
    {
        AddPart("stâlp", _cylinder, null, new Vector3(x, 1.25f, z), new Vector3(0.1f, 2.5f, 0.1f), new Color4(0.15f, 0.15f, 0.17f, 1.0f));

        _lampPos[i] = new Vector3(x, 2.65f, z);
        _lampPower[i] = Tween.Float(1.0f, 1.0f, 1.0f, Easing.EaseInOut);

        // becul nu are material, deci se deseneaza fara lumina
        _bulbs[i] = AddObject("bec", _sphere);
        _bulbs[i].Transform.Position = _lampPos[i];
        _bulbs[i].Transform.Scale = new Vector3(0.3f);
        _bulbs[i].ShowNormals = false;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _time += dt;

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            _nextLamp = 0;
            _lampDelay = 0.0f;
            ConsolePanel.PrintMessage($"felinarele: {(_lampsOn ? "se aprind" : "se sting")}");
        }

        if (input.WasPressed(ToggleSpot))
        {
            _spotOn = !_spotOn;
            _spotPower.GoTo(_spotOn ? 1.0f : 0.0f, 0.5f);
            ConsolePanel.PrintMessage($"lanterna: {(_spotOn ? "pornită" : "oprită")}");
        }

        // felinarele se schimba pe rand, la 0.4 secunde
        _lampDelay -= dt;
        if (_nextLamp < LampCount && _lampDelay <= 0.0f)
        {
            _lampPower[_nextLamp].GoTo(_lampsOn ? 1.0f : 0.0f, 1.0f);
            _nextLamp++;
            _lampDelay = 0.4f;
        }

        foreach (Tween t in _lampPower) t.Update(dt);
        _spotPower.Update(dt);

        SetUniforms();
    }

    private void SetUniforms()
    {
        // parametrii se regleaza pe _night, ferestrele primesc aceleasi valori
        foreach (UniformParam p in _night.Params) _windows.Uniforms.Set(p.Uniform, p.Value);

        // le pun pe materiale si nu in SetFrameUniforms, altfel ajung si la shaderele din laborator
        foreach (Material m in Materials)
        {
            m.Uniforms.Set("uAmbient", new Vector3(0.06f, 0.07f, 0.11f));
            m.Uniforms.Set("uMoonDir", new Vector3(0.5f, -1.0f, -0.4f));
            m.Uniforms.Set("uMoonColor", new Vector3(0.55f, 0.65f, 1.0f));

            m.Uniforms.Set("uLampColor", LampColor);
            for (int i = 0; i < LampCount; i++)
            {
                m.Uniforms.Set($"uLampPos[{i}]", _lampPos[i]);
                m.Uniforms.Set($"uLampPower[{i}]", LampIntensity(i));
            }

            // lanterna pleaca din camera
            m.Uniforms.Set("uSpotPos", Camera.Position);
            m.Uniforms.Set("uSpotDir", (Camera.Target - Camera.Position).Normalized());
            m.Uniforms.Set("uSpotPower", _spotPower.Scalar);
        }

        // becul e mai luminos cand felinarul e aprins
        for (int i = 0; i < LampCount; i++)
        {
            Vector3 c = LampColor * (0.15f + 0.85f * LampIntensity(i));
            _bulbs[i].Tint = new Color4(c.X, c.Y, c.Z, 1.0f);
        }
    }

    // intensitatea + un palpait mic, diferit la fiecare felinar
    private float LampIntensity(int i) =>
        _lampPower[i].Scalar * (0.94f + 0.06f * MathF.Sin(_time * (5.0f + 2.0f * i) + i));

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : intensitate {_night.Uniforms.Get<float>("uMoonStrength"):0.00}";
        yield return $"Felinare       : {string.Join(", ", _lampPower.Select(t => t.Scalar.ToString("0.00")))}";
        yield return $"Lanterna       : {(_spotOn ? "pornită" : "oprită")}, unghi {_night.Uniforms.Get<float>("uSpotAngle"):0}°";
    }
}
