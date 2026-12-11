namespace App;

using App.Util;
using OpenTK.Mathematics;

/// ------------------------------
/// Skybox
/// ------------------------------
public static class Skybox {
    private const uint MESH_ID = 888888;
    private const string MESH_TYPE = "sphere";
    private const string TEX_PATH = "";

    private const float POS_X = 0.0f;
    private const float POS_Y = 0.0f;
    private const float POS_Z = 0.0f;

    private const float SIZE = 100.0f;

    /* Set */ public static void S(Mesh mesh) {
        mesh.Load(MESH_ID, MESH_TYPE);
        mesh.SetColor(MESH_ID, 0.3f, 0.8f, 0.5f);
        mesh.SetScale(MESH_ID, SIZE);
        mesh.SetHasLit(MESH_ID, false);
        mesh.SetHasAO(MESH_ID, false);
        mesh.SetPosition(MESH_ID, POS_X, POS_Y, POS_Z);
        //mesh.SetTexture(MESH_ID, texId);
    }
}

/// ------------------------------
/// Scene
/// ------------------------------
public class Scene {
    private const int TERRAIN_COLS = 20;
    private const int TERRAIN_ROWS = 20;

    private const string MESH_TYPE = "cube";

    private const float POS_X = 0.0f;
    private const float POS_Y = 0.0f;
    private const float POS_Z = 0.0f;

    private readonly Mesh mesh;
    private readonly CollisionManager collisionManager;
    private readonly StructureBuilder structureBuilder;
    
    private bool loaded = false;

    public Scene(Mesh mesh, CollisionManager collisionManager) {
        this.mesh = mesh;
        this.collisionManager = collisionManager;
        this.structureBuilder = new StructureBuilder(mesh);
    }

    // Add Lighting
    private void AddLighting() {
        var lights = mesh.GetLightingManager();
        lights.Add(LightType.AMBIENT).SetColor("#212121").SetIntensity(0.5f);
        lights.Add(LightType.DIRECTIONAL)
          .SetColor("#ffffff")
          .SetDirection(-3.0f, -5.0f, -3.0f)
          .SetIntensity(1.0f);
        lights.Add(LightType.POINT).SetColor("#1219e0").SetPosition(3.0f, 1.0f, -5.0f).SetIntensity(3.0f);
    }

    // Build Chamber
    private void BuildChamber() {
        uint sid = 7777;
        var s = structureBuilder.Build(sid, "cube", 
            sides: new SideConfig {
                Front =     """
                            #####
                            #@@@#
                            #@@@#
                            #@@@#
                            #####
                            """,
                Back =      """
                            #####
                            #@@@#
                            #@@@#
                            #@@@#
                            #####
                            """,
                Left =      """
                            ###
                            @@@
                            @@@
                            @@@
                            ###
                            """,
                Right =     """
                            ###
                            @@@
                            @@@
                            @@@
                            ###
                            """,
                Top =       """
                            ###
                            ###
                            ###
                            ###
                            ###
                            """,
                Bottom =    """
                            ###
                            ###
                            ###
                            ###
                            ###
                            """,
                Middle =    """
                            #
                            """,
            }, 
            origin: new Vector3(-5.0f, 3.0f, -5.0f)
        );
        foreach(var id in s) {
            collisionManager.Set(id, CollisionType.STATIC_COLLIDER);
            if(mesh.IsTint(id)) {
                string side = mesh.GetTintSide(id);
                if(side == nameof(SideConfig.Front))    mesh.SetTintColor(id, new Vector3(1, 0, 0));
                if(side == nameof(SideConfig.Back))     mesh.SetTintColor(id, new Vector3(0, 1, 0));
                if(side == nameof(SideConfig.Left))     mesh.SetTintColor(id, new Vector3(0, 0, 1));
                if(side == nameof(SideConfig.Right))    mesh.SetTintColor(id, new Vector3(1, 1, 0));
            }
        }
    }

    /**
     * Set
     */
    private void Set() {
        var bounds = mesh.GetBounds(MESH_TYPE);
        float cx = bounds.size.X;
        float cz = bounds.size.Z;

        uint id2 = 9999999;
        mesh.Load(id2, "cube");
        mesh.SetPosition(id2, 3.0f, 1.0f, -3.0f);
        mesh.SetColor(id2, 0.1f, 0.1f, 0.1f);
        collisionManager.Set(id2, CollisionType.STATIC_COLLIDER);

        uint id3 = 99999999;
        mesh.Load(id3, "cube");
        mesh.SetPosition(id3, 4.0f, 1.0f, -4.0f);
        mesh.SetColor(id3, 0.8f, 0.8f, 0.8f);
        uint texId1 = mesh.GetTextureLoader().Load(id3, "joe.jpg");  mesh.SetTexture(id3, texId1);
        collisionManager.Set(id3, CollisionType.STATIC_COLLIDER);

        uint id4 = 13131;
        mesh.LoadModel(id4, "dino.obj");
        mesh.SetPosition(id4, 3.0f, 1.0f, -5.0f);
        uint texId2 = mesh.GetTextureLoader().Load(id4, "rd.png");  mesh.SetTexture(id4, texId2);
        collisionManager.Set(id4, CollisionType.STATIC_COLLIDER);
        
        BuildChamber();

        for(int x = 0; x < TERRAIN_COLS; x++) {
            for(int z = 0; z < TERRAIN_ROWS; z++) {
                uint id = Id.Next();
                mesh.Load(id, MESH_TYPE);

                float v = 2.0f;
                float px = (x - TERRAIN_COLS / v) * cx;
                float pz = (z - TERRAIN_ROWS / v) * cz;
                mesh.SetPosition(id, px, POS_Y, pz);
                mesh.SetColor(id, 0.5f, 0.5f, 0.5f);

                collisionManager.Set(id, CollisionType.STATIC_COLLIDER);
            }
        }
    }

    /**
     * Update
     */
    public void Update() {
        if(!loaded) return;
        
        Vector3 activeTint = Vector3.One;
        foreach(var t in mesh.GetTints()) {
            uint id = t.Key;
            activeTint = mesh.GetTintColor(id);
            break;
        }

        DeferredPass.SetTint(activeTint);
    }

    /**
     * Render
     */
    public void Render() {
        if(!loaded) {
            Set();
            Skybox.S(mesh);
            AddLighting();
            
            loaded = true;
        }
    }
}