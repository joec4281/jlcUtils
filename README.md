A plugin for Take Command Console that I use to test ideas.

Use at your own risk.

This is just a scratch project to test ideas that I have.

**`2026-12-17`**  
I've added a new command, `TMPSTORE`  
I've added a new function, `@TMPSTORE`

Review the `TMPVIEW.BTM` file for an example of how to use this command and function. 

**`2026-12-09`**  
As of the November 10, 2026 update for C# .NET 11,  
declaring `int*` and taking `&number` no longer require an unsafe context;  
de-referencing the pointer still does.  
  
I have added the `UNSAFE2` command to demonstrate this.  
  
I have also made changes to the `jlcutils.csproj` file so as to use these new features.  
  
```powershell
<TargetFramework>netstandard2.0</TargetFramework>
<LangVersion>9.0</LangVersion>
<AllowUnsafeBlocks>true</AllowUnsafeBlocks>
```

Ref: https://jpsoft.com/forums/threads/using-pointers-in-a-net-plugin.13411/post-78460

**`2026-12-03`**  
After doing more testing with the `CSX` command,  
this does not look like a usable solution for people who want a simple plugin solution.

For the `CSX` command,  
the main dependency group in my build is the four Roslyn assemblies  
`Microsoft.CodeAnalysis.CSharp.Scripting.dll`,  
`Microsoft.CodeAnalysis.Scripting.dll`,  
`Microsoft.CodeAnalysis.CSharp.dll`,  
and `Microsoft.CodeAnalysis.dll`  
—plus their supporting assemblies.  

I discovered this by copying the `jlcutils.dll` plugin to an empty folder,  
loading the plugin,   
and attempting to use the `CSX` command from the plugin.

```powershell
E:\Utils>plugin /l jlcutils.dll


E:\Utils>plugin /i jlcutils
Module:      jlcutils.dll
Name:        jlcUtils
Author:      Joe Caverly
Email:       jlcaverly@pm.me
Web:         https://github.com/JoeC4281
Description: Demonstrates calling TCC commands from .NET
Implements:  CSTEST,CSX,DIRCOUNT,UNSAFE,WINDOWLIST,@CSTEST,@TCCEVAL
Version:     2026.12  Build 3

E:\Utils>csx
TCC: Unknown command "csx"
```


Further, the `Microsoft.CodeAnalysis.*` Roslyn scripting assemblies are not part of the stock .NET Framework that is installed on Microsoft Windows. 

The `CSTEST` command also requires the `CSScriptLibrary.dll`,  
which is not part of the stock .NET Framework or Windows installation. 

```powershell
E:\Utils>cstest

TCC: Unknown command "cstest"
```

Thus, it would seem that creating plugins using C# is limited to simple tasks,    
and is excellent when you want to combine C# and callbacks into TCC.

Ref: https://jpsoft.com/help/_net-plugins-calling-tcc-comma.htm 

Joe 

**`2026.12.01`**  
I have removed compatibility for `cscs.exe`    

I have removed `template.csx`
  
I am now focusing on being compatible with `dotnet-script.exe`  

I have been using `dotnet-script.exe` to run `.csx` files as such;  

```powershell
E:\...\jlcUtils>dotnet-script calc.csx
64
1000000
```
  
This works as it should,  
but a `.dll` is created on-disk,  
and is stored in the `%TEMP` folder.  
  
From my research,  
`dotnet-script` cannot create the `.dll` in-memory.  
  
Roslyn itself can compile to a `MemoryStream`,  
but using that means hosting the script myself    
(or switching to a runner that explicitly supports in-memory compilation),  
rather than invoking `dotnet-script`.

So, I have re-written the `CSX` command to do just that.  
  
```powershell
E:\...\jlcUtils>jlcutils$csx calc.csx
64
1000000
```
  
A `.dll` is no longer created on the disk.

The compiled code is now stored in memory.  
  
The downside is,  
`NativeStdout` does not re-direct the output from a `.csx` file run using the CSX command.  
  
So, if I want `.csx` output re-directed,    
I must rely on `dotnet-script.exe` 
  
Not sure how I can work around this,  
but for now,  
this works for me.   

Run .CSX scripts from memory, instead of disk  
https://jpsoft.com/forums/threads/run-csx-scripts-from-memory-instead-of-disk.13548/
  
***   

Add the ability to allow output from a TCC .NET plugin to be re-directed.  
Ref: https://jpsoft.com/forums/threads/add-the-ability-to-allow-output-from-a-tcc-net-plugin-to-be-re-directed.13446/  
  
Using Pointers in a .NET plugin  
Ref: https://jpsoft.com/forums/threads/using-pointers-in-a-net-plugin.13411/  
  
C# Run  
Ref: https://jpsoft.com/forums/threads/c-run.13392/#post-77645   
