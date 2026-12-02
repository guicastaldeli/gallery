namespace App;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

public class Window : NativeWindow {
    public static int WINDOW_WIDTH = 1280;//784;
    public static int WINDOW_HEIGHT = 720;//440;
    private static string WINDOW_TITLE = "Gallery";

    public bool IsRunning => !IsExiting;
    public void SwapBuffers() => Context.SwapBuffers();
    
    public Window() : base(new NativeWindowSettings() {
        ClientSize = new Vector2i(WINDOW_WIDTH, WINDOW_HEIGHT),
        Title =      WINDOW_TITLE,
        API =        ContextAPI.OpenGL,
        APIVersion = new Version(4, 3),
        Profile =    ContextProfile.Core,
        Vsync =      VSyncMode.Off
    }) {
        Context.MakeCurrent();
        Resize += e => {
            WINDOW_WIDTH = e.Width;
            WINDOW_HEIGHT = e.Height;
            GL.Viewport(0, 0, e.Width, e.Height);
        };
    }

    /**
     * Init
     */
    public void Init() {
        float v = 0.0f;
        ProcessEvents(v);
    }
}