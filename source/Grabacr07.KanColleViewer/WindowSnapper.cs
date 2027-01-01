using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Grabacr07.KanColleViewer.Win32;

namespace Grabacr07.KanColleViewer
{
	internal sealed class WindowSnapper : IDisposable
	{
		private const int SnapDistance = 12;
		private readonly Window window;
		private readonly Func<IEnumerable<Window>> getSnapTargets;
		private HwndSource? source;
		private NativeMethods.Point? dragStartCursor;
		private NativeMethods.Rect dragStartRect;
		private bool dragFailed;

		public WindowSnapper(Window window, Func<IEnumerable<Window>> getSnapTargets)
		{
			this.window = window;
			this.getSnapTargets = getSnapTargets;
			window.SourceInitialized += this.HandleSourceInitialized;
			this.AttachSource();
		}

		private void HandleSourceInitialized(object? sender, EventArgs e) => this.AttachSource();

		private void AttachSource()
		{
			if (this.source != null) return;
			var handle = new WindowInteropHelper(this.window).Handle;
			if (handle == IntPtr.Zero) return;
			this.source = HwndSource.FromHwnd(handle);
			if (this.source == null)
			{
				Trace.TraceError("Window snapping: could not find the window's HwndSource.");
				return;
			}
			this.source.AddHook(this.HandleMessage);
		}

		private IntPtr HandleMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
		{
			if (message == NativeMethods.WM_ENTERSIZEMOVE || message == NativeMethods.WM_EXITSIZEMOVE)
			{
				this.dragStartCursor = null;
				this.dragFailed = false;
			}
			else if (message == NativeMethods.WM_MOVING && lParam != IntPtr.Zero && !this.dragFailed)
			{
				if (this.window.WindowState != WindowState.Normal || (NativeMethods.GetKeyState(NativeMethods.VK_LBUTTON) & 0x8000) == 0)
				{
					this.dragStartCursor = null;
					return IntPtr.Zero;
				}

				if (!NativeMethods.GetCursorPos(out var cursor))
				{
					this.FailDrag("GetCursorPos", new Win32Exception(Marshal.GetLastWin32Error()).Message);
					return IntPtr.Zero;
				}
				if (!this.TryGetVisibleBounds(hwnd, out var currentBounds, out var visibleBounds)) return IntPtr.Zero;

				var dpi = NativeMethods.GetDpiForWindow(hwnd);
				if (dpi == 0)
				{
					this.FailDrag("GetDpiForWindow", "The window DPI could not be obtained.");
					return IntPtr.Zero;
				}

				var proposed = Marshal.PtrToStructure<NativeMethods.Rect>(lParam);
				if (this.dragStartCursor == null)
				{
					this.dragStartCursor = cursor;
					this.dragStartRect = proposed;
				}

				// 吸着後もマウスの移動量を保持し、一定距離を越えると自然に離れるようにする。
				var left = this.dragStartRect.Left + cursor.X - this.dragStartCursor.Value.X;
				var top = this.dragStartRect.Top + cursor.Y - this.dragStartCursor.Value.Y;
				var width = proposed.Right - proposed.Left;
				var height = proposed.Bottom - proposed.Top;
				var visibleLeft = left + visibleBounds.Left - currentBounds.Left;
				var visibleTop = top + visibleBounds.Top - currentBounds.Top;
				var visibleRight = left + width + visibleBounds.Right - currentBounds.Right;
				var visibleBottom = top + height + visibleBounds.Bottom - currentBounds.Bottom;
				var threshold = (int)Math.Ceiling(SnapDistance * dpi / 96.0);
				var bestDistanceX = threshold + 1;
				var bestDistanceY = threshold + 1;
				var offsetX = 0;
				var offsetY = 0;

				foreach (var target in this.getSnapTargets())
				{
					if (ReferenceEquals(target, this.window) || !target.IsVisible || target.WindowState == WindowState.Minimized) continue;
					var targetHandle = new WindowInteropHelper(target).Handle;
					if (targetHandle == IntPtr.Zero) continue;
					if (!this.TryGetVisibleBounds(targetHandle, out _, out var targetBounds)) return IntPtr.Zero;

					if (visibleTop < targetBounds.Bottom && visibleBottom > targetBounds.Top)
					{
						ChooseOffset(targetBounds.Left - visibleRight, ref bestDistanceX, ref offsetX);
						ChooseOffset(targetBounds.Right - visibleLeft, ref bestDistanceX, ref offsetX);
					}
					if (visibleLeft < targetBounds.Right && visibleRight > targetBounds.Left)
					{
						ChooseOffset(targetBounds.Top - visibleBottom, ref bestDistanceY, ref offsetY);
						ChooseOffset(targetBounds.Bottom - visibleTop, ref bestDistanceY, ref offsetY);
					}
				}

				proposed.Left = left + offsetX;
				proposed.Top = top + offsetY;
				proposed.Right = proposed.Left + width;
				proposed.Bottom = proposed.Top + height;
				Marshal.StructureToPtr(proposed, lParam, false);
				handled = true;
				return new IntPtr(1);
			}
			return IntPtr.Zero;
		}

		private static void ChooseOffset(int offset, ref int bestDistance, ref int bestOffset)
		{
			var distance = Math.Abs(offset);
			if (distance >= bestDistance) return;
			bestDistance = distance;
			bestOffset = offset;
		}

		private bool TryGetVisibleBounds(IntPtr hwnd, out NativeMethods.Rect windowBounds, out NativeMethods.Rect visibleBounds)
		{
			visibleBounds = default;
			if (!NativeMethods.GetWindowRect(hwnd, out windowBounds))
			{
				this.FailDrag("GetWindowRect", new Win32Exception(Marshal.GetLastWin32Error()).Message);
				return false;
			}
			var result = NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
				out var frame, Marshal.SizeOf<NativeMethods.Rect>());
			if (result < 0)
			{
				this.FailDrag("DwmGetWindowAttribute", $"HRESULT 0x{result:X8}");
				return false;
			}

			// DWM の物理座標を、WM_MOVING と GetWindowRect の座標系に合わせる。
			var topLeft = new NativeMethods.Point { X = frame.Left, Y = frame.Top };
			var bottomRight = new NativeMethods.Point { X = frame.Right, Y = frame.Bottom };
			if (!NativeMethods.PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref topLeft)
				|| !NativeMethods.PhysicalToLogicalPointForPerMonitorDPI(hwnd, ref bottomRight))
			{
				this.FailDrag("PhysicalToLogicalPointForPerMonitorDPI", "The window bounds could not be converted.");
				return false;
			}
			visibleBounds = new NativeMethods.Rect { Left = topLeft.X, Top = topLeft.Y, Right = bottomRight.X, Bottom = bottomRight.Y };
			return true;
		}

		private void FailDrag(string operation, string detail)
		{
			Trace.TraceError($"Window snapping failed in {operation}: {detail}");
			this.dragFailed = true;
			this.dragStartCursor = null;
		}

		public void Dispose()
		{
			this.window.SourceInitialized -= this.HandleSourceInitialized;
			this.source?.RemoveHook(this.HandleMessage);
			this.source = null;
		}
	}
}
