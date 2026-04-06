using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System.Drawing;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Numerics;

namespace PhysicalEngine
{
    public class PhysicalBody
    {
        public float mass;
        public float centerX;
        public float centerY;
        public float radius;
        public float velocityX;
        public float velocityY;

        public PhysicalBody(float mass, float centerX, float centerY, float radius, float velocityX, float velocityY)
        {
            this.mass = mass;
            this.centerX = centerX;
            this.centerY = centerY;
            this.radius = radius;
            this.velocityX = velocityX;
            this.velocityY = velocityY;
        }
    }

    public class Window : GameWindow
    {
        private int obj1VertexBufferHandle;
        private int obj1VertexArrayHandle;

        private int obj2VertexBufferHandle;
        private int obj2VertexArrayHandle;

        private int shaderProgramHandle;

        public static int segments = 50;

        public static float obj1Radius = 0.05f;
        public static float obj2Radius = 0.05f;

        public float[] obj1Vertices;
        public float[] obj2Vertices;

        public PhysicalBody obj1 = new PhysicalBody(80f, -0.7f, 0.7f, obj1Radius, 0.5f, 0.0f);
        public PhysicalBody obj2 = new PhysicalBody(80f, 0.7f, -0.7f, obj2Radius, -0.5f, 0.0f);

        private float totalTime = 0f;
        private float deltaTime = 0f;

        const float G = 0.04f;

        public Window() 
            : base(GameWindowSettings.Default, NativeWindowSettings.Default) 
        {
            UpdateFrequency = 144.0f;
            VSync = VSyncMode.On;
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            totalTime += (float)args.Time;
            deltaTime = (float)args.Time;

            //-------PHYSICS---------

            float dx = obj2.centerX - obj1.centerX;
            float dy = obj2.centerY - obj1.centerY;
            float length = MathF.Sqrt(dx * dx + dy * dy);

            if (length < 0.001f) length = 0.001f;

            if (length <= obj1.radius + obj2.radius) Console.WriteLine("Collision!");

            //Those are not directions explicitly, they are just basically sin and cos of the angle we need to decompose the force on forceX and forceY
            //forceX = force_magnitude * cos(x) = force_magnitude * (dx / length)
            //forceY = force_magnitude * sin(x) = force_magnitude * (dy / length)
            float directionX = dx / length;     //cos(x)
            float directionY = dy / length;     //sin(x)

            //The applied forces are the same in magnitude for both bodies, they only differ in direction
            float force_magnitude = (G * obj1.mass * obj2.mass) / (length * length);

            //Decomposing forces
            float force1X = directionX * force_magnitude;
            float force1Y = directionY * force_magnitude;

            float force2X = -directionX * force_magnitude;
            float force2Y = -directionY * force_magnitude;

            //Accelerations
            float obj1AccelerationX = force1X / obj1.mass;
            float obj1AccelerationY = force1Y / obj1.mass;

            float obj2AccelerationX = force2X / obj2.mass;
            float obj2AccelerationY = force2Y / obj2.mass;

            //Changing velocities for both bodies
            obj1.velocityX += obj1AccelerationX * deltaTime;
            obj1.velocityY += obj1AccelerationY * deltaTime;

            obj2.velocityX += obj2AccelerationX * deltaTime;
            obj2.velocityY += obj2AccelerationY * deltaTime;

            //Calculating the coordinates of centres of those bodies
            obj1.centerX += obj1.velocityX * deltaTime;
            obj1.centerY += obj1.velocityY * deltaTime;

            obj2.centerX += obj2.velocityX * deltaTime;
            obj2.centerY += obj2.velocityY * deltaTime;

            //----------------------

            //Calculating vertices coordinates
            obj1Vertices = createCircleVertexArray(obj1.radius, obj1.centerX, obj1.centerY);
            obj2Vertices = createCircleVertexArray(obj2.radius, obj2.centerX, obj2.centerY);

            GL.BindBuffer(BufferTarget.ArrayBuffer, obj1VertexBufferHandle);
            GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, obj1Vertices.Length * sizeof(float), obj1Vertices);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            GL.BindBuffer(BufferTarget.ArrayBuffer, obj2VertexBufferHandle);
            GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, obj2Vertices.Length * sizeof(float), obj2Vertices);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }

        protected override void OnLoad()
        {
            this.CenterWindow(new Vector2i(1280, 1280));
            this.Title = "Physical Engine";

            GL.ClearColor(Color4.Black);

            //Here we make arrays that hold the info of the coordinates of each vertice (x, y) of our circles
            obj1Vertices = createCircleVertexArray(obj1.radius, obj1.centerX, obj1.centerY);
            obj2Vertices = createCircleVertexArray(obj2.radius, obj2.centerX, obj2.centerY);

            SetupObjectBuffers(obj1Vertices, out obj1VertexBufferHandle, out obj1VertexArrayHandle);
            SetupObjectBuffers(obj2Vertices, out obj2VertexBufferHandle, out obj2VertexArrayHandle);

            CompileShaders();

            base.OnLoad();
        }

        protected override void OnUnload()
        {
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            GL.DeleteBuffer(obj1VertexBufferHandle);
            GL.DeleteVertexArray(obj1VertexArrayHandle);

            GL.DeleteBuffer(obj2VertexBufferHandle);
            GL.DeleteVertexArray(obj2VertexArrayHandle);

            GL.DeleteProgram(this.shaderProgramHandle);

            base.OnUnload();
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            GL.Clear(ClearBufferMask.ColorBufferBit);

            GL.UseProgram(shaderProgramHandle);

            GL.BindVertexArray(obj1VertexArrayHandle);
            GL.DrawArrays(PrimitiveType.TriangleFan, 0, segments + 2);

            GL.BindVertexArray(obj2VertexArrayHandle);
            GL.DrawArrays(PrimitiveType.TriangleFan, 0, segments + 2);

            this.SwapBuffers();
            base.OnRenderFrame(args);
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            GL.Viewport(0, 0, e.Width, e.Height);
            base.OnResize(e);
        }

        public float[] createCircleVertexArray(float radius, float centerX, float centerY)
        {
            int segments = 50;
            float[] vertices = new float[(segments + 2) * 2];

            // First vertex: center of circle
            vertices[0] = centerX;
            vertices[1] = centerY;

            // Generate perimeter vertices (including the last one that repeats the first)
            for (int i = 0; i <= segments; i++)
            {
                float angle = 2 * MathF.PI * i / segments;
                vertices[(i + 1) * 2] = centerX + radius * MathF.Cos(angle);
                vertices[(i + 1) * 2 + 1] = centerY + radius * MathF.Sin(angle);
            }

            return vertices;
        }

        private void SetupObjectBuffers(float[] vertices, out int bufferHandle, out int arrayHandle)
        {
            // Create buffer
            bufferHandle = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, bufferHandle);
            GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.DynamicDraw);

            // Create vertex array
            arrayHandle = GL.GenVertexArray();
            GL.BindVertexArray(arrayHandle);
            GL.BindBuffer(BufferTarget.ArrayBuffer, bufferHandle);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }

        private void CompileShaders()
        {
            string vertexShaderCode = @"
            #version 330 core
            layout (location = 0) in vec2 aPosition;
            void main() 
            {
                gl_Position = vec4(aPosition, 0.0f, 1.0f);
            }";

            string fragmentShaderCode = @"
            #version 330 core
            out vec4 pixelColor;
            void main() 
            {
                pixelColor = vec4(0.2f, 0.5f, 1.0f, 1.0f);
            }";

            // Compile vertex shader
            int vertexShaderHandle = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(vertexShaderHandle, vertexShaderCode);
            GL.CompileShader(vertexShaderHandle);

            // Check compilation (for debugging)
            GL.GetShader(vertexShaderHandle, ShaderParameter.CompileStatus, out int success);
            if (success == 0)
            {
                string infoLog = GL.GetShaderInfoLog(vertexShaderHandle);
                Console.WriteLine($"Vertex Shader Error: {infoLog}");
            }

            // Compile fragment shader
            int fragmentShaderHandle = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(fragmentShaderHandle, fragmentShaderCode);
            GL.CompileShader(fragmentShaderHandle);

            // Link program
            shaderProgramHandle = GL.CreateProgram();
            GL.AttachShader(shaderProgramHandle, vertexShaderHandle);
            GL.AttachShader(shaderProgramHandle, fragmentShaderHandle);
            GL.LinkProgram(shaderProgramHandle);

            // Clean up
            GL.DetachShader(shaderProgramHandle, vertexShaderHandle);
            GL.DetachShader(shaderProgramHandle, fragmentShaderHandle);
            GL.DeleteShader(vertexShaderHandle);
            GL.DeleteShader(fragmentShaderHandle);
        }
    }
}