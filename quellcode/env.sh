CSC=/usr/lib/dotnet/sdk/10.0.116/Roslyn/bincore/csc.dll
R=/usr/lib/mono/4.8-api
REFS="-r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll -r:$R/System.Drawing.dll -r:$R/System.Windows.Forms.dll -r:$R/System.Security.dll -r:$R/System.Web.Extensions.dll"
csc(){ dotnet $CSC -nologo -nostdlib -noconfig -langversion:latest -optimize+ -deterministic -nowarn:1591,8981,1701,1702,0436 $REFS "$@"; }
