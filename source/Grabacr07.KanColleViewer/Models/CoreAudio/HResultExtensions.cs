using System.Runtime.InteropServices;

namespace Grabacr07.KanColleViewer.Models.CoreAudio
{
	internal static class HResultExtensions
	{
		extension(int hResult)
		{
			/// <summary>
			/// HRESULT 値が S_OK (0) 以外の場合、<see cref="COMException"/> をスローします。
			/// </summary>
			public void ThrowIfError(string message = "Session is not found.")
			{
				if (hResult != 0) throw new COMException(message, hResult);
			}
		}
	}
}
