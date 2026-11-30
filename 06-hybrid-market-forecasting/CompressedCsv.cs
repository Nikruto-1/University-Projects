using System.IO.Compression;
using System.Text;
namespace HybridMarketForecast;
public static class CompressedCsv
{
 public static async Task<string> ReadAsync(Stream input,CancellationToken token=default,int maximum=14000000)
 {
  using var gzip=new GZipStream(input,CompressionMode.Decompress,leaveOpen:true);using var output=new MemoryStream();var buffer=new byte[32768];
  while(true){int read=await gzip.ReadAsync(buffer,token);if(read==0)break;if(output.Length+read>maximum)throw new ArgumentException("Decompressed CSV exceeds the 14 MB limit.");await output.WriteAsync(buffer.AsMemory(0,read),token);}
  return new UTF8Encoding(false,true).GetString(output.ToArray());
 }
}
