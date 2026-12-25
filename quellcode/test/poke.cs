using System;using System.IO;using System.Linq;using System.Text;
using Hst.Amiga.RigidDiskBlocks;using Hst.Amiga.FileSystems.Pfs3;using Hst.Amiga.FileSystems;
class P{ static void Main(string[] a){ Go(a).GetAwaiter().GetResult(); }
 static async System.Threading.Tasks.Task Go(string[] a){
  using(var f=new FileStream(a[0],System.IO.FileMode.Open,FileAccess.ReadWrite)){
   var r=await RigidDiskBlockReader.Read(f); var p=r.PartitionBlocks.First();
   var v=await Pfs3Volume.Mount(f,p);
   if(a[1]=="del"){ await v.ChangeDirectory(a[2]); await v.Delete(a[3]); }
   else if(a[1]=="put"){ await v.ChangeDirectory(a[2]); try{await v.Delete(a[3]);}catch(Exception){} using(var s=await v.OpenFile(a[3],Hst.Amiga.FileSystems.FileMode.Write,true,true)){var b=a[4][0]=='@'?System.IO.File.ReadAllBytes(a[4].Substring(1)):Encoding.GetEncoding(28591).GetBytes(a[4].Replace("\\n","\n"));s.Write(b,0,b.Length);} }
   else if(a[1]=="get"){ await v.ChangeDirectory(a[2]); using(var s=await v.OpenFile(a[3],Hst.Amiga.FileSystems.FileMode.Read,false,true))using(var o=System.IO.File.Create(a[4]))s.CopyTo(o); }
   await v.DisposeAsync(); } } }
