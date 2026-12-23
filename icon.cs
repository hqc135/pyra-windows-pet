using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
class IconBuilder {
  public static void Main(string[] a) {
    using(var src = new Bitmap(a[0]))
    using(var outp = new BinaryWriter(File.Create("Pyra.ico"))) {
      int[] sizes={16,24,32,48,64,128,256};
      int offset=6+16*sizes.Length;
      outp.Write((short)0);outp.Write((short)1);outp.Write((short)sizes.Length);
      var parts=new byte[sizes.Length][];
      for(int i=0;i<sizes.Length;i++){
        int n=sizes[i];
        using(var b=new Bitmap(n,n))
        using(var g=Graphics.FromImage(b))
        using(var ms=new MemoryStream()){
          g.InterpolationMode=InterpolationMode.HighQualityBicubic;
          g.PixelOffsetMode=PixelOffsetMode.HighQuality;
          g.DrawImage(src,new Rectangle(0,0,n,n),new Rectangle(0,-36,src.Width,src.Width),GraphicsUnit.Pixel);
          b.Save(ms,ImageFormat.Png);
          parts[i]=ms.ToArray();
        }
        outp.Write((byte)n);outp.Write((byte)n);outp.Write((short)0);outp.Write((short)1);outp.Write((short)32);
        outp.Write(parts[i].Length);outp.Write(offset);offset+=parts[i].Length;
      }
      foreach(byte[] buf in parts)outp.Write(buf);
    }
  }
}
