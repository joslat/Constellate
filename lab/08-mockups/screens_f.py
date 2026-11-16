import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib2 import *
CR=['Everything','Checkpoint Lab','resume-import']
def hm(t): return f'1{int(t)//60}:{int(t)%60:02d}'
def timeline_sessions():
    begin(); head('Timeline  ·  task','resume-import','4 sessions, one after another  ·  5 deliveries  ·  1 rule changed')
    x0,ppm,NOW=190,12.6,66.0; X=lambda t: x0+t*ppm
    for t in range(0,61,10): line(X(t),180,X(t),644,LN,1,'2 5'); mono(X(t),170,hm(t),11,T3,'middle')
    yY,yD,yS,y1,y2,y3,y4=218,270,304,388,452,516,580
    for (y,a_,b_) in [(yY,'You',''),(yD,'import.checkpoint','m'),(yS,'summary.format','m'),(y1,'chat 1','Implementer'),(y2,'chat 2','Exporter'),(y3,'chat 3','Reviewer'),(y4,'chat 4','Implementer')]:
        if b_=='m': mono(72,y+4,a_,10.5,T2)
        elif b_: tx(72,y,a_,12.5,T,600); tx(72,y+15,b_,11,T3)
        else: tx(72,y+4,a_,12.5,T,600)
    line(72,340,1040,340,LN)
    # the rules as bars
    rect(X(1),yD-8,X(47)-X(1),16,'none',T3,1.25,8,'4 3'); tx(X(1)+12,yD+4,'R1',11,T2,600); tx(X(1)+32,yD+4,'an assumption',11,T3)
    rect(X(47),yD-8,X(NOW)-X(47),16,T,T,1.5,8,fo=0.14); tx(X(47)+12,yD+4,'R2',11,T,600); tx(X(47)+32,yD+4,'said by you',11,T2)
    rect(X(0),yS-8,X(NOW)-X(0),16,T,T2,1.25,8,fo=0.06); tx(X(0)+12,yS+4,'R1',11,T,600); tx(X(0)+32,yS+4,'said by you',11,T2)
    # you
    line(X(47),yY+9,X(47),y3-9,T,1.25)
    you(X(0),yY,r=6.5); tx(X(0)+14,yY+4,'Export a summary of the imported rows.',11,T2)
    you(X(47),yY,r=7.5); tx(X(47)-14,yY+4,'The importer must save each row and its checkpoint together.',11,T,400,'end')
    def bar(y,a_,b_,live=False): rect(X(a_),y-9,X(b_)-X(a_),18,BLUE,BLUE,1.5,5,fo=0.2 if not live else 0.32)
    def got(y,t,lab,stroke=T,below=False): diamond(X(t),y,5,stroke=stroke,sw=1.4,fill=G); mono(X(t),y+(24 if below else -15),lab,9.5,stroke if stroke!=T else T2,'middle')
    def wrote(y,t,name): circ(X(t),y,4.2,G,T2,1.5); mono(X(t),y+24,name,9.5,T3,'middle')
    bar(y1,2,12); got(y1,2.6,'R1'); wrote(y1,11,'ImportBatch.cs@1'); line(X(11)+6,y1,X(31)-10,y1,E,1,'2 4'); chk(X(31),y1,False,'23 of 24')
    bar(y2,14,22); got(y2,14.4,'R1'); wrote(y2,21,'SummaryExport.cs@1')
    bar(y3,36,48); got(y3,36.7,'R1'); got(y3,44.6,'proposes R2',WARN,True); diamond(X(47.1),y3,5,stroke=T,sw=1.4,fill=G); mono(X(47.1)+9,y3-15,'R2',9.5,T2)
    bar(y4,49,59,True); got(y4,49.5,'R2'); wrote(y4,56,'ImportBatch.cs@2'); chk(X(58),y4,True,'24 of 24')
    line(X(NOW),180,X(NOW),644,T,1.25); tx(X(NOW)-7,196,'now',11,T,600,'end')
    ly=690; lx=72
    for (kind,lab) in [('got','a session received a revision'),('prop','it proposed one'),('file','a file it wrote'),('chk','a check on that file'),('you','you said it')]:
        if kind=='got': diamond(lx+6,ly-4,5,stroke=T,sw=1.4,fill=G)
        elif kind=='prop': diamond(lx+6,ly-4,5,stroke=WARN,sw=1.4,fill=G)
        elif kind=='file': circ(lx+6,ly-4,4.2,G,T2,1.5)
        elif kind=='chk': rect(lx,ly-10,12,12,G,GOOD,1.5,3)
        else: you(lx+6,ly-4,r=5.5)
        tx(lx+20,ly,lab,11.5,T3); lx+=40+tw(lab,11.5)
    tx(72,ly+26,'A lane is a session, in the order they started. Above the line are you and the rules themselves, so a change of rule is a point in time like any other.',11.5,T3)
    frame2(CR,2,0,[dict(CP1[0],st='rest')],clock='11:06:00',t=66,strip=STRIP)
    y=108; diamond(1106,y-4,5.5,stroke=T2,sw=1.4,fill='none'); cap(1122,y,'Deliveries'); mono(1420,y,'resume-import',11.5,T3,'end'); y+=30
    y=para(1100,y,'Who received which revision',320,15,T,21,600)+3
    y=para(1100,y,'Each row is one RECEIVED relationship in the ledger. It says what a session was given, when, and how.',320,13,T2,20)+10
    line(1100,y,1420,y,LN); y+=28
    for (t_,s_,r_,p_,old) in [('10:02','chat 1  ·  Implementer','R1','ctx-import-01  ·  tool returned',True),('10:14','chat 2  ·  Exporter','summary R1','ctx-summary-01  ·  tool returned',False),('10:36','chat 3  ·  Reviewer','R1','ctx-review-01  ·  tool returned',True),('10:47','chat 3  ·  Reviewer','R2','ctx-review-02  ·  sent by you',False),('10:49','chat 4  ·  Implementer','R2','ctx-import-02  ·  tool returned',False)]:
        mono(1100,y,t_,11.5,T3); tx(1146,y,s_,12.5,T); mono(1420,y,r_,11.5,WARN if old else T2,'end'); mono(1146,y+17,p_,10.5,T3); y+=44
    y=acts(y-6,[('Only replaced rules','o'),('Show the query','o')])
    para(1100,y+4,'Amber is a revision that has since been replaced.',320,11.5,T3,17)
    end('timeline-a-sessions')
def pill(x,y,label,sel=False):
    w_=tw(label,12.5,500)+28; rect(x,y,w_,28,PR if sel else 'none',LN if not sel else 'none',1,14); tx(x+w_/2,y+18.5,label,12.5,T if sel else T2,500,'middle'); return x+w_+8
def basis(x,y,kind,text):
    if kind=='you': you(x+5,y-4,r=5)
    elif kind=='assumed': circ(x+5,y-4,4.5,'none',T2,1.25,'2.5 2.5')
    else: circ(x+5,y-4,4,T2)
    tx(x+18,y,text,12.5,T2)
def memory_decision():
    begin(); head('Memory','Workspace mind  ·  Checkpoint Lab','4 items in .mind/  ·  3 rules  ·  1 fact')
    x=72
    for (lb,sel) in [('All 4',True),('Rules 3',False),('Facts 1',False)]: x=pill(x,144,lb,sel)
    tx(962,163,'Show replaced',12.5,T2,400,'end'); rect(972,149,32,18,PR,LS,1,9); circ(995,158,5.5,T)
    hy=206
    for (cx,lb,an) in [(118,'Key','start'),(276,'The rule now','start'),(690,'Basis','start'),(852,'Held by','start'),(926,'Check','start'),(1040,'Since','end')]: cap(cx,hy,lb,anchor=an)
    line(72,hy+12,1040,hy+12,LN)
    rows=[('you','import.checkpoint','The importer must save each row and its checkpoint together.','you','said by you','2 sessions','ok','10:47',True),
          ('you','summary.format','Export a summary of the imported rows.','you','said by you','1 session','','10:00',False),
          ('assumed','import.batch-size','Read the input in batches of 500 rows.','assumed','assumed by chat 1','1 session','','10:05',False),
          ('fact','input.rows','The sample input has 24 rows.','seen','observed by a check','2 sessions','','10:31',False)]
    y=hy+44
    for (g,key,text,bk,bt,held,ck,since,sel) in rows:
        if sel: rect(60,y-28,992,48,R,'none',0,6); rect(60,y-28,2.5,48,T)
        if g=='you': diamond(92,y-4,7,stroke=T,sw=1.5,fill=G); circ(92,y-4,1.8,T)
        elif g=='assumed': diamond(92,y-4,7,stroke=T2,sw=1.25,fill=G,dash='3 2.5')
        else: star(92,y-4,8,stroke=T2,sw=1.25,fill=G)
        mono(118,y,key,11.5,T2); tx(276,y,text,13,T,600 if sel else 400); basis(690,y,bk,bt); tx(852,y,held,12.5,T2)
        if ck: rect(926,y-11,13,13,G,GOOD,1.5,3); path(f'M 929.2 {y-4.4} L 931.6 {y-1.8} L 936 {y-7.2}',GOOD,1.5); tx(945,y,'passed',12.5,T2)
        else: tx(926,y,'none',12.5,T3)
        mono(1040,y,since,11.5,T3,'end'); line(72,y+20,1040,y+20,LN); y+=48
    y+=18; cap(72,y,'import.checkpoint  ·  2 revisions'); y+=18
    def card(x,y,w,h,title,more,right,text,got,made,ok,dim):
        op=0.75 if dim else 1; rect(x,y,w,h,P,LN if dim else LS,1,8,fo=0.7)
        tx(x+18,y+28,title,13.5,T2 if dim else T,600,deco='line-through' if dim else ''); tx(x+26+tw(title,13.5,600),y+28,more,11.5,T3); tx(x+w-18,y+28,right,11.5,T3 if dim else T2,400,'end')
        para(x+18,y+54,text,w-36,13,T2 if dim else T,19); line(x+18,y+86,x+w-18,y+86,LN)
        cap(x+18,y+110,'Received by'); xx=x+18
        for (s_,b_) in got: disc(xx+9,y+128,'CP',op=op); tx(xx+24,y+132.5,s_,12.5,T2 if dim else T); xx+=32+tw(s_,12.5); tx(xx-2,y+132.5,b_,11,T3); xx+=tw(b_,11)+18
        cap(x+18,y+162,'Made with it'); circ(x+26,y+180,6,G,T2,1.4); mono(x+40,y+184,made,11,T2); mx=x+52+tw(made,11,400,'m')
        c=GOOD if ok else CRIT; rect(mx,y+173,13,13,G,c,1.5,3)
        if ok: path(f'M {mx+3.2} {y+179.6} L {mx+5.6} {y+182.2} L {mx+10} {y+176.8}',c,1.5)
        else: line(mx+3.5,y+176.5,mx+9.5,y+182.5,c,1.5); line(mx+9.5,y+176.5,mx+3.5,y+182.5,c,1.5)
        tx(mx+20,y+184,'24 of 24 rows' if ok else '23 of 24 rows',11.5,T3)
    card(72,y,452,204,'R1','an assumption, 10:01','replaced at 10:47','Save the cursor, then write the row.',[('chat 1','tool returned'),('chat 3','tool returned')],'ImportBatch.cs@1',False,True)
    arrow(588,y+102,532,y+102,T3,1.25); cap(560,y+92,'replaces',anchor='middle')
    card(596,y,444,204,'R2','said by you, 10:47','the rule now','The importer must save each row and its checkpoint together.',[('chat 3','sent by you'),('chat 4','tool returned')],'ImportBatch.cs@2',True,False)
    tx(72,y+236,'Basis: a ring with a dot is something you said. A dashed ring is an assumption an agent made. A filled dot was observed by a check or a hook.',11.5,T3)
    comp={'to':('mind','The mind'),'ph':'Ask, or write Decision: to record one','deliver':'Answers now'}
    frame2(CR[:2],3,0,[dict(CP1[0],st='rest')],clock='11:06:00',t=66,strip=STRIP,comp=comp)
    y=insp('dec','Decision','import.checkpoint','The importer must save each row and its checkpoint together.','Said by you at 10:47, as your answer to chat 3.',
        [('File','.mind/Decision/import.checkpoint.md','mono'),('In Git','On feature/resume-import. Reviewed with the pull request.','text'),('Your words','Kept as typed, in chat 3 at 10:47','text')])
    acts(y+2,[('Correct','p'),('Pin','o'),('Retract','x')])
    end('memory-a-decision')
def hcard(x,y,m,sub,wins,hrows,src,w=316,h=216):
    rect(x,y,w,h,P,LN,1,8); disc(x+25,y+28,m); tx(x+42,y+32.5,LONG[m],13.5,T,600); tx(x+w-16,y+32.5,sub,11.5,T3,400,'end'); line(x,y+50,x+w,y+50,LN); yy=y+76
    for (lab,b_,s_,rs) in wins:
        tx(x+16,yy,lab,12,T2); budget(x+104,yy-8,64,b_,s_,HUE[m],'low' if b_+s_>=80 else 'ok',h=6); mono(x+178,yy,f'{b_+s_}%',11.5,T); tx(x+w-16,yy,rs,11,T3,400,'end'); yy+=24
    yy+=4
    for (lab,n,note) in hrows:
        tx(x+16,yy,lab,12,T2); hearts(x+104,yy-4,n,HUE[m]); tx(x+w-16,yy,note,11,T3,400,'end'); yy+=24
    tx(x+16,y+h-14,src,11,T3)
def presence_budget():
    begin(); head('Presence','Everything','3 harnesses set up  ·  4 workspaces  ·  1 session working')
    cap(72,166,'Harnesses')
    hcard(72,180,'CP','monthly allowance',[('This month',58,4,'resets 1 Dec')],[],'No resets to hold')
    hcard(400,180,'CC','5-hour and weekly',[('5 hours',18,0,'resets 19:10'),('Week',41,0,'resets Thu 05:00'),('Week, Fable',69,0,'resets Thu 05:00')],[('Weekly resets',2,'first ends 10 Dec'),('Fable resets',3,'end 8 Mar')],'Resets entered by you, 15 Nov')
    hcard(728,180,'CX','5-hour and weekly',[('5 hours',7,0,'resets 20:40'),('Week',23,0,'resets Mon 09:00')],[('Resets',1,'ends 30 Nov')],'Reported by Codex')
    cap(72,436,'Workspaces'); hy=464
    for (cx,lb,an) in [(92,'Workspace','start'),(330,'Harness','start'),(490,'Sessions','start'),(640,'Waiting on you','start'),(800,'Used here today','start'),(1040,'Last','end')]: cap(cx,hy,lb,anchor=an)
    line(72,hy+12,1040,hy+12,LN); y=hy+46
    rows=[('Checkpoint Lab','resume-import','CP','work','1 working, 3 ended','',(4,'4% of the month'),'now',True),('shop','checkout retry','CC','wait','1 waiting','A permission, 3 min',(12,'12% of the week'),'3 min',False),
          ('notes-site','','CX','rest','resting','',(2,'2% of the week'),'yesterday',False),('agent-memory-dotnet','','CP','off','none','',None,'Monday',False)]
    for (name,task,m,st,ss,wait,used,last,sel) in rows:
        if sel: rect(60,y-30,992,52,R,'none',0,6); rect(60,y-30,2.5,52,T)
        tx(92,y-(6 if task else 0),name,13,T,600 if sel else 400)
        if task: mono(92,y+12,task,10.5,T3)
        disc(339,y-4,m); tx(356,y,LONG[m],12.5,T2); sg(498,y-4,st,HUE[m]); tx(514,y,ss,12.5,T2)
        if wait: diamond(646,y-4,5,stroke=WARN,sw=1.25,fill=WARN,fo=0.28); tx(660,y,wait,12.5,T)
        else: tx(640,y,'nothing',12.5,T3)
        if used: rect(800,y-7,60,6,LN,rx=3); rect(800,y-7,max(6,60*used[0]/100),6,HUE[m],rx=3); tx(870,y,used[1],11.5,T2)
        else: tx(800,y,'nothing',12.5,T3)
        tx(1040,y,last,11.5,T3,400,'end'); line(72,y+22,1040,y+22,LN); y+=52
    tx(72,y+10,'A workspace usually has one harness. A budget belongs to the harness and not to the workspace, so it is drawn once, at the top.',11.5,T3)
    tx(72,y+30,'A heart is a limit reset you hold. Hollow hearts are empty places. A harness without resets shows no hearts at all.',11.5,T3)
    chips=[{'m':'CP','st':'work','bare':True},{'m':'CC','st':'wait','bare':True},{'m':'CX','st':'rest','bare':True}]
    frame2(['Everything'],0,0,chips,lane=[('CC','shop: Claude Code asks to run the database migration','3:10',[('Open','p')])],clock='10:52:00',t=52,strip=STRIP[:3]+[(49,52,'CP'),(30,52,'CC')],dots=(0,),wait=48.8)
    y=insp('CC','Harness','Claude Code','Claude Code','Three windows, and two kinds of reset. Claude Code reports the windows. The resets are kept in Claude’s own settings, so the count here is what you entered.',
        [('Tightest window','Week, Fable: 69% used, back on Thursday at 05:00','text'),('Resets you hold','2 weekly and 3 Fable','text'),('Past the limits','Usage credits are off','text')])
    y=acts(y+2,[('Open Claude’s usage page','o'),('Change the count','o')])
    para(1100,y+4,'A reset is used in the Claude app, under Settings and then Usage. Constellate opens that page. It does not press the button.',320,11.5,T3,17)
    end('presence-a-budget')

def bcard(x,m,src,wins,extra,hrows,foot,button):
    w=300; rect(x-18,104,w+36,512,P,LN,1,8); disc(x+9,132,m); tx(x+26,136.5,LONG[m],13.5,T,600); tx(x+w,136.5,src,11.5,T3,400,'end'); line(x-18,154,x+w+18,154,LN); y=184
    for (lab,b_,s_,rs) in wins:
        cap(x,y,lab); cap(x+w,y,rs,anchor='end'); budget(x,y+12,w,b_,s_,HUE[m],'low' if b_+s_>=80 else 'ok',h=8)
        mono(x,y+40,f'{b_+s_}% used',11.5,T); tx(x+w,y+40,f'{s_}% of it by this session' if s_ else 'no session here now',11.5,T3,400,'end'); y+=66
    tx(x,y,extra[0],12.5,T2); mono(x+w,y,extra[1],11.5,T2,'end'); y+=14; line(x-18,y,x+w+18,y,LN); y+=28
    cap(x,y,'Resets you hold'); y+=26
    if not hrows: tx(x,y,'This harness has no resets to hold.',12,T3); y+=24
    for (lab,n,note) in hrows:
        tx(x,y,lab,12.5,T); hearts(x+112,y-4,n,HUE[m],s=6); tx(x+w,y,note,11.5,T3,400,'end'); y+=28
    para(x,y+4,foot,w,11.5,T3,17)
    if button: btn(x,572,button[0],button[1])
def budget_sheet():
    h=676; begin(h); tx(40,46,'One gauge for every harness',20,T,600); tx(40,72,'What is used, what this session added, when it comes back, and the resets you hold. Three harnesses report three different things.',13,T2)
    bcard(58,'CP','reported by Copilot',[('This month',58,4,'back on 1 Dec, in 15 days')],('Past the allowance','pay per request: off'),[],'Copilot counts requests in a month. There is nothing to reset early, so no hearts are drawn.',None)
    bcard(406,'CC','windows from Claude Code',[('5 hours',14,4,'back at 19:10, in 2 h 12'),('Week, all models',38,3,'back Thu 05:00'),('Week, Fable',65,4,'back Thu 05:00')],('Usage credits','off'),[('Weekly',2,'first ends 10 Dec'),('Fable',3,'end 8 Mar')],'You entered the resets on 15 Nov. Claude Code does not report them.',('Open Claude’s usage page','o'))
    bcard(754,'CX','reported by Codex',[('5 hours',5,2,'back at 20:40, in 3 h 42'),('Week',21,2,'back Mon 09:00')],('Credits','none'),[('Resets',1,'ends 30 Nov')],'Codex reports the count and can spend one when asked. Constellate asks only after your click.',('Use a reset','o'))
    x=1106; rect(1088,104,312,512,R,LS,1,8); cap(x,132,'How it reads'); y=162
    for (b_,s_,st,lab,sub) in [(30,6,'ok','Plenty','dim: used before, bright: this session'),(78,8,'low','Low','past the mark at 80%'),(96,4,'low','Out','the session has stopped on the limit'),(None,0,'ok','Not reported','the harness says nothing')]:
        budget(x,y,120,b_,s_,BLUE,st,h=6); tx(x+134,y+7,lab,12.5,WARN if st=='low' else T,600); tx(x,y+26,sub,11,T3); y+=50
    line(1088,y-6,1400,y-6,LN); y+=22; cap(x,y,'Hearts'); y+=28
    for (n,sub) in [(5,'more than four held'),(3,'three held, one place empty'),(1,'the last one'),(0,'none left')]:
        hearts(x,y,n,ORANGE,s=6); tx(x+100,y+4.5,sub,11.5,T3); y+=30
    tx(x,y+6,'No hearts at all: that harness has',11.5,T3); tx(x,y+23,'no resets.',11.5,T3)
    tx(40,h-24,'Numbers are examples. A reset is spent only by your click. The overseer may propose one and never spends one.',11.5,T3)
    end('budget-1-sheet')
def radio(x,y,on): circ(x,y,6.5,'none',T if on else T3,1.5); (circ(x,y,3,T) if on else None)
def tick(x,y): rect(x,y-11,13,13,'none',T2,1.25,3); path(f'M {x+3.2} {y-4.4} L {x+5.6} {y-1.8} L {x+10} {y-7.2}',T,1.5)
def handover():
    begin(); head('Workspace now  ·  task','resume-import','GitHub Copilot is almost out for this month  ·  the task is not finished')
    d=0.3; TY=420
    line(72,TY,1040,TY,LN,1.5,op=0.6)
    for i in range(3): poly(hexpts(96+22*i,TY,8),G,BLUE,1.5,0.5)
    sess(952,TY,'chat 4','Implementer','since 10:49',st='stall',op=0.6)
    # the sheet
    sx,sy,sw_,sh=206,150,628,640; rect(sx,sy,sw_,sh,P,LS,1,10); x=sx+28; y=sy+40
    tx(x,y,'Hand over resume-import',17,T,600); tx(sx+sw_-28,y,'proposed by the overseer',11.5,T3,400,'end'); y+=24
    tx(x,y,'Copilot has 4% of this month left. The check at row 7 has not run yet.',13,T2); y+=20; line(sx,y,sx+sw_,y,LN); y+=28
    cap(x,y,'From'); y+=24; disc(x+9,y-4,'CP'); tx(x+26,y,'GitHub Copilot  ·  chat 4  ·  Implementer',12.5,T); budget(sx+sw_-178,y-8,84,92,4,BLUE,'low'); tx(sx+sw_-28,y,'96%',11.5,WARN,400,'end'); y+=30
    cap(x,y,'To'); y+=26
    for (on,m,name,note,b_,hr) in [(True,'CC','Claude Code','room in every window',27,5),(False,'CX','Codex','room in every window',23,1),(False,None,'Stay on Copilot and wait','the month is back on 1 Dec, in 15 days',None,None)]:
        if on: rect(x-12,y-19,sw_-32,32,R,'none',0,6)
        radio(x+6,y-4,on)
        if m: disc(x+31,y-4,m); tx(x+48,y,name,12.5,T,600 if on else 400); tx(x+58+tw(name,12.5,600 if on else 400),y,note,11.5,T3); budget(sx+sw_-258,y-8,64,b_,0,HUE[m]); mono(sx+sw_-184,y,f'{b_}%',11.5,T2); hearts(sx+sw_-146,y-4,hr,HUE[m],s=5)
        else: tx(x+22,y,name,12.5,T2); tx(x+32+tw(name,12.5),y,note,11.5,T3)
        y+=34
    y+=4; line(sx,y-10,sx+sw_,y-10,LN); y+=18; cap(x,y,'Goes with it'); y+=26
    for (a_,b_,mono_) in [('The task','resume-import',True),('A packet of 2 rules','import.checkpoint R2, summary.format R1',True),('The branch','feature/resume-import at 4c1d9e2, nothing uncommitted',True),('A pointer to the transcript','chat 4 stays with Copilot',False),('A note','written from the recorded turns. You can edit it.',False)]:
        tick(x,y); tx(x+24,y,a_,12.5,T); xx=x+34+tw(a_,12.5)
        (mono(xx,y,b_,11,T3) if mono_ else tx(xx,y,b_,11.5,T3)); y+=27
    rect(x+24,y-8,sw_-80,64,R,LN,1,6)
    for i,ln in enumerate(['Row 17, before its commit: fixed and checked, 24 of 24.','Next: the same fault at row 7, after its commit.','Leave SummaryExport.cs alone.']): mono(x+36,y+11+17*i,ln,10.5,T2)
    y+=78; bxx=btn(x,y,'Hand over to Claude Code','p'); btn(bxx,y,'Not now','o')
    tx(x,y+52,'The new session starts with the task id and reads the mind, the way a fresh chat does.',11.5,T3)
    chips=[{'m':'CP','st':'stall','before':92,'sess':4,'label':'96%','state':'low'},{'m':'CC','st':'rest','before':27,'sess':0,'label':'27%','hearts':5}]
    frame2(CR,1,1,chips,lane=[('over','Copilot is at 96% of this month','0:40',[('Review the hand-over','p'),('Wait','o')])],clock='11:19:30',t=79.5,win=(15,90),strip=[(36,48,'CP'),(49,79.5,'CP')],dots=(1,),wait=78.8)
    y=thread([('sep','Overseer  ·  resume-import'),('over','','11:19','Copilot has used 96% of this month, and this session used 4% of it. The task is not finished: the check at row 7 has not run. Claude Code is attached and has room. I can hand the task over with its rules and its branch.',[('Review the hand-over','d'),('Not now','o')])])
    para(1100,y+8,'The overseer proposes. It does not move a task or spend a reset without your click.',320,11.5,T3,17)
    end('handover-1')
for f in (timeline_sessions,memory_decision,presence_budget,budget_sheet,handover): f()
print('f done')
