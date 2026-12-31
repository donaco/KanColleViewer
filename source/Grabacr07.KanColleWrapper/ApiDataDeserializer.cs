using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Grabacr07.KanColleWrapper
{
	public static class ApiDataDeserializer
	{
		[DataContract]
		private sealed class ApiResponse<T>
		{
			[DataMember]
			public T? api_data { get; set; }
		}

		/// <summary>
		/// レスポンスボディから svdata を抽出して、api_data 部分をデシリアライズします。
		/// 成功時に true を返し out にデシリアライズ結果をセットします。
		/// </summary>
		public static bool TryDeserializeApiData<T>(string? responseBody, [NotNullWhen(true)] out T? result)
		{
			result = default;
			if (string.IsNullOrEmpty(responseBody)) return false;
			try
			{
				var json = Grabacr07.KanColleWrapper.Internal.Extensions.NormalizeSvDataString(responseBody);
				if (string.IsNullOrEmpty(json))
				{
					return false;
				}

				// 高速化: まず JSON を1回読むだけで api_data を取り出す。
				// 失敗した場合や api_data が無い場合は、下の従来の方法で処理する。
				if (default(T) is null)
				{
					try
					{
						var serializer = new DataContractJsonSerializer(typeof(ApiResponse<T>));
						using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
						if (serializer.ReadObject(ms) is ApiResponse<T> { api_data: { } data })
						{
							result = data;
							return true;
						}
					}
					catch (Exception ex)
					{
						System.Diagnostics.Debug.WriteLine("TryDeserializeApiData: direct read failed: " + ex.Message);
					}
				}

				// Newtonsoft.Json でパースして api_data を取り出す
				JObject root;
				try
				{
					root = JObject.Parse(json);
				}
				catch (JsonException jex)
				{
					System.Diagnostics.Debug.WriteLine("TryDeserializeApiData: JObject.Parse failed: " + jex);
					return false;
				}

				var apiDataToken = root["api_data"];
				if (apiDataToken == null)
				{
					return false;
				}

				var apiDataString = apiDataToken.ToString(Formatting.None);

				// 優先: DataContractJsonSerializer を使ってデシリアライズ（従来の挙動を保持）
				try
				{
					var serializer = new DataContractJsonSerializer(typeof(T));
					using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(apiDataString)))
					{
						var obj = serializer.ReadObject(ms);
						if (obj is T t) { result = t; return true; }
					}
				}
				catch (Exception)
				{
					// DataContractJsonSerializer 失敗時は Newtonsoft にフォールバック
				}

				// フォールバック: Newtonsoft.Json の ToObject<T>() を試す
				try
				{
					result = apiDataToken.ToObject<T>();
					return result is not null;
				}
				catch (Exception)
				{
					// フォールバックも失敗
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine("TryDeserializeApiData failed: " + ex);
			}
			return false;
		}
	}
}
