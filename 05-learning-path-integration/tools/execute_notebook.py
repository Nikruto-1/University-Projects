from pathlib import Path
import os,sys,asyncio
import nbformat
from nbclient import NotebookClient
root=Path(__file__).resolve().parents[1]
if sys.platform=="win32":asyncio.set_event_loop_policy(asyncio.WindowsSelectorEventLoopPolicy())
os.environ["DOTNET_INTERACTIVE_CLI_TELEMETRY_OPTOUT"]="1"
notebook=nbformat.read(root/"notebooks/learning-paths.ipynb",as_version=4)
NotebookClient(notebook,timeout=180,kernel_name=".net-csharp",resources={"metadata":{"path":str(root/"notebooks")}},allow_errors=False).execute()
target=root/"results/executed-learning-paths.ipynb";target.parent.mkdir(exist_ok=True)
nbformat.write(notebook,target);print(target)
