using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Grabacr07.KanColleViewer.Models.CoreAudio;
using Vannatech.CoreAudio.Constants;
using Vannatech.CoreAudio.Enumerations;
using Vannatech.CoreAudio.Externals;
using Vannatech.CoreAudio.Interfaces;

namespace Grabacr07.KanColleViewer.Models.WebView2
{
	internal static class WebView2AudioVolume
	{
		public static void Adjust(ISet<uint> processIds, int steps)
		{
			var deviceEnumeratorType = Type.GetTypeFromCLSID(new Guid(ComCLSIDs.MMDeviceEnumeratorCLSID))
				?? throw new InvalidOperationException("音声デバイスの種類を取得できません。");
			var deviceEnumerator = (IMMDeviceEnumerator)(Activator.CreateInstance(deviceEnumeratorType)
				?? throw new InvalidOperationException("音声デバイスを取得できません。"));
			deviceEnumerator.EnumAudioEndpoints(EDataFlow.eRender, 1, out var devices).ThrowIfError();
			devices.GetCount(out var deviceCount).ThrowIfError();

			var adjusted = false;
			for (uint deviceIndex = 0; deviceIndex < deviceCount; deviceIndex++)
			{
				devices.Item(deviceIndex, out var device).ThrowIfError();
				device.Activate(new Guid(ComIIDs.IAudioSessionManager2IID), (uint)CLSCTX.CLSCTX_INPROC_SERVER,
					IntPtr.Zero, out var managerObject).ThrowIfError();
				var manager = (IAudioSessionManager2)managerObject;
				manager.GetSessionEnumerator(out var sessions).ThrowIfError();
				sessions.GetCount(out var sessionCount).ThrowIfError();

				for (var sessionIndex = 0; sessionIndex < sessionCount; sessionIndex++)
				{
					sessions.GetSession(sessionIndex, out var session).ThrowIfError();
					var sessionControl = (IAudioSessionControl2)session;
					sessionControl.GetState(out var state).ThrowIfError();
					if (state == AudioSessionState.AudioSessionStateExpired) continue;
					var result = sessionControl.GetProcessId(out var processId);
					if (result < 0) Marshal.ThrowExceptionForHR(result);
					if (!processIds.Contains(processId)) continue;

					var volume = (ISimpleAudioVolume)session;
					volume.GetMasterVolume(out var currentVolume).ThrowIfError();
					var newVolume = Math.Clamp(currentVolume + steps * 0.05f, 0f, 1f);
					volume.SetMasterVolume(newVolume, Guid.Empty).ThrowIfError();
					adjusted = true;
				}
			}

			if (!adjusted)
				throw new InvalidOperationException("ブラウザーの音声セッションが見つかりません。音声の再生中にもう一度お試しください。");
		}
	}
}
