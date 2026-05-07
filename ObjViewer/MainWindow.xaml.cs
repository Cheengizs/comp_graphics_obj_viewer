using System;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using ObjViewer.Graphics;
using ObjViewer.IO;
using ObjViewer.Math;
using ObjViewer.Models;

namespace ObjViewer
{
    public partial class MainWindow : Window
    {
        private Rasterizer _rasterizer;
        private Camera _camera;
        private Renderer _renderer;
        private Light _light;
        private Model3D _model;

        private float _angleX = 0f;
        private float _angleY = 0f;
        private float _moveSpeed = 0.1f;

        private Point _lastMousePosition;
        private bool _isDragging = false;

        private Matrix4x4 _cachedModelMatrix;
        private float _cachedAngleX = float.NaN;
        private float _cachedAngleY = float.NaN;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            int width  = (int)RenderImage.ActualWidth;
            int height = (int)RenderImage.ActualHeight;

            if (width == 0 || height == 0) { width = 800; height = 600; }

            _rasterizer = new Rasterizer(width, height);
            RenderImage.Source = _rasterizer.Bitmap;

            _camera = new Camera
            {
                Eye    = new Vector4(0, 0, 5),
                Target = new Vector4(0, 0, 0),
                Up     = new Vector4(0, 1, 0)
            };

            _light    = new Light(new Vector4(0, 0, -1));
            _renderer = new Renderer(_rasterizer, _camera, _light, width, height);

            Focus();
        }

        private void OpenFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "OBJ Files (*.obj)|*.obj|All files (*.*)|*.*",
                Title  = "Select a 3D Model"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _model = ObjParser.Parse(dlg.FileName);
                    _angleX = 0f;
                    _angleY = 0f;
                    _cachedAngleX = float.NaN;
                    Render();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }

            Focus();
        }

        private Matrix4x4 GetModelMatrix()
        {
            if (_cachedAngleX == _angleX && _cachedAngleY == _angleY)
                return _cachedModelMatrix;

            _cachedAngleX = _angleX;
            _cachedAngleY = _angleY;
            _cachedModelMatrix = Matrix4x4.CreateRotationY(_angleY) * Matrix4x4.CreateRotationX(_angleX);
            return _cachedModelMatrix;
        }

        private void Render()
        {
            if (_model == null) return;
            _renderer.Render(_model, GetModelMatrix());
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (_camera == null) return;

            Vector4 forward = _camera.GetForward();
            Vector4 right   = _camera.GetRight();
            Vector4 up      = _camera.Up;

            if (e.Key == Key.W) _camera.Move(forward, _moveSpeed);
            if (e.Key == Key.S) _camera.Move(forward, -_moveSpeed);
            if (e.Key == Key.A) _camera.Move(right, -_moveSpeed);
            if (e.Key == Key.D) _camera.Move(right, _moveSpeed);
            if (e.Key == Key.Space)   _camera.Move(up,  _moveSpeed);
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl) _camera.Move(up, -_moveSpeed);

            if (e.Key == Key.D1) _renderer.CurrentRenderMode = RenderMode.Wireframe;
            if (e.Key == Key.D2) _renderer.CurrentRenderMode = RenderMode.FlatShaded;
            if (e.Key == Key.D3) _renderer.CurrentRenderMode = RenderMode.PhongShaded;

            Render();
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_camera == null) return;
            float amount = e.Delta > 0 ? _moveSpeed * 2 : -_moveSpeed * 2;
            _camera.Move(_camera.GetForward(), amount);
            Render();
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                _isDragging = true;
                _lastMousePosition = e.GetPosition(this);
                Mouse.Capture(this);
            }
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            _isDragging = false;
            Mouse.Capture(null);
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            Point current = e.GetPosition(this);
            _angleY += (float)(current.X - _lastMousePosition.X) * 0.01f;
            _angleX += (float)(current.Y - _lastMousePosition.Y) * 0.01f;
            _lastMousePosition = current;
            Render();
        }
    }
}
