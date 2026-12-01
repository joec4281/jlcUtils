A plugin for Take Command Console that I use to test ideas.

Use at your own risk.

This is just a scratch project to test ideas that I have.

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
