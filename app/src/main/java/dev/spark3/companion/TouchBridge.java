package dev.spark3.companion;

import android.os.SystemClock;
import android.view.InputDevice;
import android.view.InputEvent;
import android.view.MotionEvent;
import java.io.*;
import java.lang.reflect.Method;
import java.util.ArrayList;

// Android 13 command-line entry point for the local ADB session only.
public final class TouchBridge {
    private static volatile boolean active;
    private static volatile long checked;
    private final ArrayList<MotionEvent.PointerProperties> ids=new ArrayList<>();
    private final ArrayList<MotionEvent.PointerCoords> points=new ArrayList<>();
    private final Object manager;
    private final Method send;
    private long start;
    private TouchBridge() throws Exception {
        Class<?> c=Class.forName("android.hardware.input.InputManager");
        manager=c.getMethod("getInstance").invoke(null);
        send=c.getMethod("injectInputEvent",InputEvent.class,int.class);
    }
    private static boolean gameFocused() throws Exception {
        Process p=new ProcessBuilder("dumpsys","window","displays").start();
        boolean ok=false;
        try(BufferedReader br=new BufferedReader(new InputStreamReader(p.getInputStream()))){
            String line;
            while((line=br.readLine())!=null)
                if(line.contains("mCurrentFocus=")&&line.contains("net.apex_designs.pb3/"))ok=true;
        }
        return p.waitFor()==0 && ok;
    }
    private void event(int action) throws Exception {
        long now=SystemClock.uptimeMillis();
        if(action==0)start=now;
        MotionEvent e=MotionEvent.obtain(start,now,action,ids.size(),
            ids.toArray(new MotionEvent.PointerProperties[0]),points.toArray(new MotionEvent.PointerCoords[0]),
            0,0,1,1,0,0,InputDevice.SOURCE_TOUCHSCREEN,0);
        try {if(!Boolean.TRUE.equals(send.invoke(manager,e,0)))throw new IOException("Input rejected");}
        finally{e.recycle();}
    }
    private void cancel() throws Exception {
        if(!ids.isEmpty())event(MotionEvent.ACTION_CANCEL);
        ids.clear();points.clear();
    }
    private void frame(String line) throws Exception {
        if(!active||SystemClock.uptimeMillis()-checked>900||line.equals("stop")){cancel();return;}
        String[] fields=line.split(",");
        if(fields.length!=10)throw new IOException("Invalid frame");
        int[] xy=new int[10];
        for(int i=0;i<10;i++)xy[i]=Integer.parseInt(fields[i]);
        for(int i=ids.size()-1;i>=0;i--){
            if(xy[ids.get(i).id*2]<0){
                event(ids.size()==1?1:6|(i<<8));
                ids.remove(i);points.remove(i);
            }
        }
        for(int n=0;n<5;n++){
            int x=xy[n*2],y=xy[n*2+1];
            if(x<0)continue;
            if(x>=1920||y<0||y>=1080)throw new IOException("Outside screen");
            int i=0;while(i<ids.size()&&ids.get(i).id!=n)i++;
            boolean add=i==ids.size();
            if(add){
                MotionEvent.PointerProperties prop=new MotionEvent.PointerProperties();
                prop.id=n;prop.toolType=MotionEvent.TOOL_TYPE_FINGER;ids.add(prop);
                points.add(new MotionEvent.PointerCoords());
            }
            MotionEvent.PointerCoords pt=points.get(i);
            pt.x=x;pt.y=y;pt.pressure=1;pt.size=0.05f;
            if(add)event(i==0?0:5|(i<<8));
        }
        if(!ids.isEmpty())event(2);
    }
    public static void main(String[] args)throws Exception{
        if(!gameFocused())throw new IOException("Open Payback 3 first");
        TouchBridge bridge=new TouchBridge();
        active=true;checked=SystemClock.uptimeMillis();
        Thread monitor=new Thread(()->{
            try{
                while(true){
                    Thread.sleep(250);
                    if(!gameFocused()){active=false;System.out.println("FOCUS_LOST");return;}
                    checked=SystemClock.uptimeMillis();
                }
            }catch(Exception e){active=false;System.out.println("FOCUS_LOST");}
        });
        monitor.setDaemon(true);monitor.start();
        System.out.println("READY");
        try(BufferedReader in=new BufferedReader(new InputStreamReader(System.in))){
            String line;
            while((line=in.readLine())!=null){
                bridge.frame(line);
                if(!active||line.equals("stop"))break;
            }
        }finally{bridge.cancel();}
        System.exit(0);
    }
}
