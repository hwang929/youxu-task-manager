using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace TaskSprite {public static partial class Features {
 public static void RemoveUnusedContent(){Locked(()=>{Action<Todo> clean=t=>{if(t==null)return;t.project=null;t.nextAction=null;if(t.completionHistory!=null)foreach(var record in t.completionHistory)record.project=null;};var undo=UndoSteps();foreach(var step in undo)foreach(var item in step.items){clean(item.before);clean(item.after);}Write("undo.json",undo);string dir=Data("drafts");if(Directory.Exists(dir))foreach(string file in Directory.GetFiles(dir,"*.json")){string name="drafts/"+Path.GetFileName(file);var draft=Read<TaskDraft>(name,()=>null);if(draft==null)continue;foreach(var values in new[]{draft.values,draft.baseValues})if(values!=null)foreach(string key in new[]{"project","next","nextAction"})values.Remove(key);Write(name,draft);}return 0;});}
}}
