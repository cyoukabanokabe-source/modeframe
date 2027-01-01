using System;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class ModeFrame {
    int policy=3;
    string pending,updateMessage;
    bool busy,restart;
    bool allowHistory;
    CancellationTokenSource request;
    Button checkNow;
    Label progress;
    ListBox history;
    void RefreshUpdate(){
        if(progress==null || progress.IsDisposed)return;
        progress.Text=updateMessage??"";
        checkNow.Enabled=!busy && pending==null;
        history.Items.Clear();
        if(allowHistory)history.Items.AddRange(Updates.History());
    }
    void ReportUpdate(int index,string version){
        updateMessage=version+"   "+t[index];
        Updates.Record(version,t[index]);
        RefreshUpdate();
    }
    void CancelUpdate(){
        if(request!=null)request.Cancel();
        pending=null;
        updateMessage=null;
    }
    async void CheckUpdate(bool manual){
        if(done || busy || pending!=null || (!manual && policy==3))return;
        busy=true;
        var cancel=request=new CancellationTokenSource();
        cancel.CancelAfter(90000);
        var token=cancel.Token;
        string version=DiagnosticLog.Version;
        try{
            updateMessage=t[54];RefreshUpdate();
            string next=await Task.Run(()=>Updates.Latest(token),token);
            if(done || token.IsCancellationRequested)return;
            if(next==null){ReportUpdate(55,version);return;}
            version=next;
            if(manual || policy==2){
                cancel.CancelAfter(Timeout.Infinite);
                var owner=progress!=null && !progress.IsDisposed?progress.FindForm():dialog;
                if(MessageBox.Show(owner,t[66]+"  v"+next+"\n"+t[57],t[0],MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){
                    ReportUpdate(65,next);return;
                }
                if(done || token.IsCancellationRequested)return;
                cancel.CancelAfter(90000);
            }
            updateMessage=t[61];RefreshUpdate();
            await Task.Run(()=>Updates.Prepare(next,token),token);
            if(done || token.IsCancellationRequested)return;
            pending=next;
            ReportUpdate(56,next);
        }catch(Exception){if(!done && !token.IsCancellationRequested)ReportUpdate(58,version);}
        finally{
            if(!done && token.IsCancellationRequested && updateMessage!=null)ReportUpdate(58,version);
            busy=false;request=null;cancel.Dispose();
            if(!done)RefreshUpdate();
        }
    }
    Form UpdateWindow(){
        var form=new Form{Text=t[0]+"  |  "+t[47],Font=dialog.Font,Icon=dialog.Icon,BackColor=dialog.BackColor,
            ForeColor=dialog.ForeColor,StartPosition=FormStartPosition.CenterParent,
            AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(Px(660),Px(432)),
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false};
        Action<Control,int,int,int,int> add=(c,x,y,w,h)=>{
            c.SetBounds(Px(x),Px(y),Px(w),Px(h));form.Controls.Add(c);
        };
        add(new Label{Text=t[47]+"   v"+DiagnosticLog.Version},20,15,620,26);
        var mode=new ComboBox{AccessibleName=t[47],DropDownStyle=ComboBoxStyle.DropDownList};
        for(int i=48;i<=51;i++)mode.Items.Add(t[i]);
        mode.SelectedIndex=policy;
        mode.SelectionChangeCommitted+=delegate{
            try{
                if(mode.SelectedIndex==policy)return;
                Updates.SetPreference(mode.SelectedIndex);
                policy=mode.SelectedIndex;
                CancelUpdate();RefreshUpdate();
            }catch(Exception){mode.SelectedIndex=policy;MessageBox.Show(form,t[8],t[0]);}
        };
        add(mode,20,48,360,32);
        checkNow=new Button{Text=t[52],FlatStyle=FlatStyle.Flat};
        checkNow.Click+=delegate{CheckUpdate(true);};
        add(checkNow,400,44,240,35);
        add(new Label{Text=Updates.Developer?t[63]:t[62]},20,90,620,44);
        add(new Label{Text=t[64]},20,135,620,44);
        progress=new Label();add(progress,20,182,620,44);
        add(new Label{Text=t[53]},20,228,620,24);
        history=new ListBox{AccessibleName=t[53],IntegralHeight=false,HorizontalScrollbar=true};
        add(history,20,256,620,110);
        var close=new Button{Text=t[32],FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
        add(close,480,380,160,35);form.CancelButton=close;
        RefreshUpdate();
        return form;
    }
    void ShowUpdates(){allowHistory=true;using(var f=UpdateWindow())f.ShowDialog(dialog);}
}
