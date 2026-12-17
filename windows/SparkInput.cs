using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;

class SparkInput:Form {
    const string adb=@"C:\Program Files\BlueStacks_nxt\HD-Adb.exe";
    const string remote="/data/local/tmp/spark3-input-3022.apk";
    readonly string folder=AppDomain.CurrentDomain.BaseDirectory;
    readonly string prefs=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Spark3-controls.txt");
    readonly FlowLayoutPanel bar=new FlowLayoutPanel{Height=46,Width=960,Padding=new Padding(5)};
    readonly PictureBox image=new PictureBox{Width=960,Height=540,SizeMode=PictureBoxSizeMode.StretchImage,Top=48};
    readonly ComboBox target=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
    readonly NumericUpDown gain=new NumericUpDown{Minimum=1,Maximum=50,Value=10,Width=55};
    readonly Label state=new Label{Top=592,Width=955,Height=40,Left=8};
    readonly string[] names={"WASD","Camera","Fire - LMB","Use - E","Map - M"};
    Point[] pos={new Point(332,790),new Point(1220,510),new Point(1656,790),new Point(1580,780),new Point(232,232)};
    readonly HashSet<Keys> keys=new HashSet<Keys>();
    readonly Timer tick=new Timer{Interval=15};
    Process bridge;
    bool running,fire,aim,walking,drive;
    int useFrames,fireFrames,mouseCount,keyCount,clickCount,frames;
    double pendingX,pendingY;
    readonly CheckBox car=new CheckBox{Text="Drive (F6)",Width=105};
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    bool eligible(){
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(),out pid);
        return ActiveForm==this || Process.GetProcessesByName("HD-Player").Any(q=>q.Id==pid);
    }
    int x,y,still;
    Rectangle original;
    Point center;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Raw[] devices,uint count,uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,IntPtr data,ref uint size,uint header);
    [StructLayout(LayoutKind.Sequential)] struct Raw {public ushort page,usage;public uint flags;public IntPtr window;}
    int dx,dy;
    protected override void WndProc(ref Message m){
        if(m.Msg==786 && m.WParam.ToInt32()==81){
            if(running)stop();
            else if(eligible()){WindowState=FormWindowState.Normal;Activate();attempt(begin);}
            return;
        }
        if(running && m.Msg==255){
            uint size=0,header=(uint)(8+2*IntPtr.Size);
            GetRawInputData(m.LParam,0x10000003,IntPtr.Zero,ref size,header);
            if(size>=header+24 && size<4096){
                IntPtr mem=Marshal.AllocHGlobal((int)size);
                try{
                    if(GetRawInputData(m.LParam,0x10000003,mem,ref size,header)==size && Marshal.ReadInt32(mem)==0 && (Marshal.ReadInt16(mem,(int)header)&1)==0){
                        mouseCount++;dx+=Marshal.ReadInt32(mem,(int)header+12);dy+=Marshal.ReadInt32(mem,(int)header+16);
                    }
                }finally{Marshal.FreeHGlobal(mem);}
            }
        }
        base.WndProc(ref m);
    }
    Process start(string args){
        return Process.Start(new ProcessStartInfo(adb,"-s emulator-5554 "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true});
    }
    string run(string args){
        using(Process p=start(args)){
            p.StandardInput.Close();
            var err=p.StandardError.ReadToEndAsync();
            string result=p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if(p.ExitCode!=0)throw new Exception(err.Result+result);
            return result;
        }
    }
    void capture(){
        if(!run("shell dumpsys window displays").Split('\n').Any(l=>l.Contains("mCurrentFocus=")&&l.Contains("net.apex_designs.pb3/")))throw new Exception("Open Payback 3 on emulator-5554 first.");
        using(Process p=start("exec-out screencap -p"))
        using(MemoryStream data=new MemoryStream()){
            p.StandardOutput.BaseStream.CopyTo(data);data.Position=0;
            using(Image shot=Image.FromStream(data)){
                if(shot.Width!=1920||shot.Height!=1080)throw new Exception("Set BlueStacks to 1920 x 1080.");
                if(image.Image!=null)image.Image.Dispose();
                image.Image=new Bitmap(shot);
            }
        }
        state.Text="F8 capture / Esc release / F6 drive. Right-click the steering wheel on a refreshed preview to enter. Disable BlueStacks mapping.";
    }
    void begin(){
        if(running)return;
        if(image.Image==null){capture();return;}
        string apk=Path.Combine(folder,"Spark-3-3.0.2.2.apk");
        if(!File.Exists(apk))throw new Exception("Place Spark-3-3.0.2.2.apk beside SparkInput.exe.");
        run("push \""+apk+"\" "+remote);
        bridge=start("shell CLASSPATH="+remote+" app_process /system/bin dev.spark3.companion.TouchBridge");
        bridge.StandardInput.NewLine="\n";
        var ready=bridge.StandardOutput.ReadLineAsync();
        if(!ready.Wait(5000)||ready.Result!="READY"){
            bridge.StandardInput.Close();throw new Exception("Open Payback 3 in BlueStacks on Android 13. "+(ready.IsCompleted?ready.Result:"Timeout"));
        }
        original=Bounds;
        center=Screen.FromControl(this).Bounds.Location;
        center.Offset(Screen.FromControl(this).Bounds.Width/2,Screen.FromControl(this).Bounds.Height/2);
        TopMost=true;Opacity=0.03;
        Bounds=new Rectangle(center.X-90,center.Y-80,180,160);
        bar.Visible=false;image.Visible=false; ActiveControl=null;
        Cursor.Position=center;Cursor.Clip=new Rectangle(center.X-2,center.Y-2,5,5);Cursor.Hide();
        drive=car.Checked;pendingX=pendingY=0;useFrames=fireFrames=mouseCount=keyCount=clickCount=frames=0;keys.Clear();fire=aim=walking=false;dx=dy=0;running=true;tick.Start();
    }
    void stop(){
        if(!running)return;
        running=false;tick.Stop();Cursor.Clip=Rectangle.Empty;Cursor.Show();
        try{bridge.StandardInput.WriteLine("stop");bridge.StandardInput.Close();}catch{}
        bridge.Dispose();
        TopMost=false;Opacity=1;Bounds=original;bar.Visible=true;image.Visible=true;
        state.Text=String.Format("Stopped | Keys {0} | Raw mouse {1} | Clicks {2} | Frames {3} | F8 resumes",keyCount,mouseCount,clickCount,frames);
    }
    void frame(){
        if(bridge.HasExited||ActiveForm!=this){stop();return;}
        int h=(keys.Contains(Keys.D)?1:0)-(keys.Contains(Keys.A)?1:0);
        int v=(keys.Contains(Keys.S)?1:0)-(keys.Contains(Keys.W)?1:0);
        var a=Enumerable.Repeat(-1,10).ToArray();
        frames++;
        if(drive){
            if(h!=0){a[0]=h<0?220:445;a[1]=790;}
            if(v!=0){a[4]=1654;a[5]=v<0?685:894;}
            if(fire||fireFrames>0){a[2]=1462;a[3]=786;}
            if(keys.Contains(Keys.E)||useFrames>0){a[6]=1588;a[7]=160;}
            dx=dy=0;
        }else{
        if(h!=0||v!=0){
            double radius=(keys.Contains(Keys.ShiftKey)?145:107)/Math.Sqrt(h*h+v*v);
            a[0]=Math.Min(1919,Math.Max(0,pos[0].X+(walking?(int)(h*radius):0)));a[1]=Math.Min(1079,Math.Max(0,pos[0].Y+(walking?(int)(v*radius):0)));
            walking=true;
        }else walking=false;
        pendingX+=dx*(double)gain.Value/10;pendingY+=dy*(double)gain.Value/10;dx=dy=0;
        if(Math.Abs(pendingX)>=.5||Math.Abs(pendingY)>=.5){
            still=0;
            if(!aim){x=pos[1].X;y=pos[1].Y;aim=true;}
            else{
                int sx=(int)Math.Round(Math.Min(26,Math.Max(-26,pendingX*.75)),MidpointRounding.AwayFromZero);
                int sy=(int)Math.Round(Math.Min(26,Math.Max(-26,pendingY*.75)),MidpointRounding.AwayFromZero);
                if(sx==0&&Math.Abs(pendingX)>=.5)sx=Math.Sign(pendingX);
                if(sy==0&&Math.Abs(pendingY)>=.5)sy=Math.Sign(pendingY);
                if(Math.Abs(x+sx-pos[1].X)>300||Math.Abs(y+sy-pos[1].Y)>300||x+sx<1||x+sx>1918||y+sy<1||y+sy>1078)aim=false;
                else{x+=sx;y+=sy;pendingX-=sx;pendingY-=sy;}
            }
        }else if(++still>5)aim=false;
        if(aim){a[2]=x;a[3]=y;}
        if(fire||fireFrames>0){a[4]=pos[2].X;a[5]=pos[2].Y;}
        if(keys.Contains(Keys.E)||useFrames>0){a[6]=pos[3].X;a[7]=pos[3].Y;}
        }
        if(useFrames>0)useFrames--;
        if(fireFrames>0)fireFrames--;
        if(keys.Contains(Keys.M)){a[8]=pos[4].X;a[9]=pos[4].Y;}
        bridge.StandardInput.WriteLine(string.Join(",",a));
    }
    void attempt(Action op){try{op();}catch(Exception e){stop();state.Text=e.Message;}}
    SparkInput(){
        Text="Spark 3   /   BlueStacks Input   ·   1080p";KeyPreview=true;
        ClientSize=new Size(960,635);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;ShowInTaskbar=true;
        BackColor=Color.FromArgb(25,23,31);ForeColor=Color.Lavender;

        var refresh=new Button{Text="Refresh",Width=110};
        var go=new Button{Text="Start (F8)",Width=110};
        target.Items.AddRange(names);target.SelectedIndex=0;
        bar.Controls.AddRange(new Control[]{refresh,target,new Label{Text="Mouse × 0.1",TextAlign=ContentAlignment.MiddleCenter},gain,car,go});
        Controls.AddRange(new Control[]{bar,image,state});
        if(File.Exists(prefs)){
            var values=File.ReadAllLines(prefs);
            for(int i=0;i<5&&i<values.Length;i++){
                var pair=values[i].Split(',');int px,py;
                if(pair.Length==2&&int.TryParse(pair[0],out px)&&int.TryParse(pair[1],out py)&&px>=0&&px<1920&&py>=0&&py<1080)pos[i]=new Point(px,py);
            }
        }
        image.Paint+=(o,e)=>{for(int i=0;i<5;i++){
            int u=pos[i].X/2,v=pos[i].Y/2;
            e.Graphics.DrawEllipse(Pens.Yellow,u-9,v-9,18,18);
            e.Graphics.DrawString(names[i],Font,Brushes.Yellow,u+10,v);
        }};
        image.MouseClick+=(o,e)=>{if(image.Image==null)return;
            if(e.Button==MouseButtons.Right){
                pos[3]=new Point(e.X*2,e.Y*2);car.Checked=false;
                attempt(()=>{begin();if(running)useFrames=5;});return;
            }
            pos[target.SelectedIndex]=new Point(e.X*2,e.Y*2);image.Invalidate();
            attempt(()=>File.WriteAllLines(prefs,pos.Select(pt=>pt.X+","+pt.Y)));};
        refresh.Click+=(o,e)=>attempt(capture);go.Click+=(o,e)=>attempt(begin);
        KeyDown+=(o,e)=>{if(e.KeyCode==Keys.F6){
                if(keys.Add(Keys.F6)){
                    car.Checked=!car.Checked;drive=car.Checked;walking=aim=false;pendingX=pendingY=0;
                    if(running)bridge.StandardInput.WriteLine("-1,-1,-1,-1,-1,-1,-1,-1,-1,-1");
                    System.Media.SystemSounds.Beep.Play();
                }
                e.SuppressKeyPress=true;return;
            }
            if(e.KeyCode==Keys.F8&&!running){e.SuppressKeyPress=true;attempt(begin);}
            else if(running){e.SuppressKeyPress=true;if(e.KeyCode==Keys.Escape)stop();else{keyCount++;keys.Add(e.KeyCode);if(e.KeyCode==Keys.E)useFrames=3;}}};
        KeyUp+=(o,e)=>keys.Remove(e.KeyCode);
        MouseDown+=(o,e)=>{if(running&&e.Button==MouseButtons.Left){fire=true;fireFrames=3;clickCount++;}};
        MouseUp+=(o,e)=>fire=false;
        tick.Tick+=(o,e)=>attempt(frame);
        Deactivate+=(o,e)=>stop();FormClosing+=(o,e)=>stop();
        Shown+=(o,e)=>{RegisterHotKey(Handle,81,16384,119);Activate();if(!RegisterRawInputDevices(new[]{new Raw{page=1,usage=2}},1,(uint)Marshal.SizeOf(typeof(Raw)))){go.Enabled=false;state.Text="Mouse unavailable";return;}attempt(capture);};
    }
    [STAThread] static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new SparkInput());}
}
