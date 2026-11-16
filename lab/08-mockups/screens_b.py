import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
LANE=[('CP','Which retry policy should PaymentClient use?','0:42',[("Use the overseer's draft",'d'),('Open','o')])]
MIND={'to':('mind','The mind'),'ph':'Ask a question, or type MATCH','deliver':'Answers now, as a path on the canvas'}
WS=[('shop','C:\\src\\shop','2 tasks',('wait','work','rest'),1,'now'),('ledger-api','C:\\src\\ledger-api','1 task',('work','off','rest'),0,'3 minutes ago'),('docs-site','C:\\src\\docs-site','no open task',('rest','rest','off'),0,'yesterday'),('infra','C:\\src\\infra','1 task',('off','stall','off'),0,'2 hours ago')]
def mini(x,y,m,st):
    if st=='off': sg(x,y,'off')
    else: agent(x,y,m,st,r=11,name=False)
def ws_panel():
    y=insp('ws','Workspace','shop','shop','One repository. Its shared mind holds 9 decisions, 11 facts and 4 tasks.',[('Home checkout','C:\\src\\shop','mono'),('Stores','.relate/  working store      .mind/  shared mind','mono'),('Attached','Copilot at three levels. Claude Code and Codex at two.','text')])
    y=given(y,'Live sessions  ·  3',[('CP','Copilot  ·  session 3','waiting on you'),('CC','Claude Code  ·  session 1','working'),('CX','Codex  ·  session 2','resting')])
    acts(y+6,[('Open','p'),('Run constellate check','o')])
def presence_list():
    begin(); head('Presence','Everything','4 workspaces  ·  3 harnesses  ·  1 workspace needs you')
    for (x,t,an) in [(72,'Workspace','start'),(540,'Copilot','middle'),(680,'Claude Code','middle'),(820,'Codex','middle'),(900,'Needs you','middle'),(1048,'Last activity','end')]: cap(x,176,t,anchor=an)
    line(72,188,1048,188,LN)
    for i,(n,pth,tk,sts,need,when) in enumerate(WS):
        y=188+76*i
        if i==0: rect(60,y+1,1000,74,PR,'none',0,6); rect(60,y+8,2.5,60,T)
        tx(80,y+32,n,15,T,600); mono(80,y+53,pth,11,T3); tx(80+tw(pth,11,400,'m')+16,y+53,tk,11.5,T3)
        for j,m in enumerate(('CP','CC','CX')): mini(540+140*j,y+38,m,sts[j])
        if need: sg(888,y+38,'wait'); tx(904,y+43,str(need),15,T,600)
        else: tx(900,y+43,'0',15,T3,400,'middle')
        tx(1048,y+42,when,12,T2,400,'end'); line(72,y+76,1048,y+76,LN)
    tx(72,530,'Filled: working.  Ring: waiting or stalled.  Outline: resting.  Dash: not attached here.',11.5,T3)
    frame(['Everything'],0,0,lane=LANE,dots=(0,),comp={'to':('mind','The mind  ·  everything'),'ph':'Ask across every workspace','deliver':'Answers now'}); ws_panel(); end('presence-1-list')
def presence_grid():
    begin(); head('Presence','Everything','Two pinned workspaces, and the grid of all four')
    for k,(n,sts,sub) in enumerate([('shop',('wait','work','rest'),'3 agents  ·  1 waiting on you'),('ledger-api',('work','off','rest'),'2 agents  ·  nothing waiting')]):
        x=72+500*k; rect(x,150,476,190,P,LN,1,6); tx(x+20,180,n,15,T,600); tx(x+20,200,sub,12,T2); cx,cy=x+330,250
        circ(cx,cy,52,'none',LN,1.25,'3 5'); diamond(cx-10,cy-12,7,stroke=T2,sw=1.25,fill=G); star(cx+16,cy-18,6,stroke=T2,sw=1.25,fill=G); circ(cx+8,cy+14,5,G,T2,1.25); circ(cx-18,cy+16,5,G,T2,1.25)
        for (m,st,(dx,dy)) in zip(('CP','CC','CX'),sts,[(-96,0),(86,-50),(86,50)]):
            if st!='off': line(cx+dx*0.74,cy+dy*0.74,cx+dx*0.56,cy+dy*0.56,LN); mini(cx+dx,cy+dy,m,st)
        btn(x+20,290,'Open','o',28); tx(x+20,246,'Pinned',11,T3)
    for (x,t,an) in [(72,'Workspace','start'),(900,'Needs you','middle'),(1048,'Handled','end')]: cap(x,392,t,anchor=an)
    for j,m in enumerate(('CP','CC','CX')): disc(520+130*j-34,388,m); tx(520+130*j-20,392.5,NAME[m],12,T2)
    line(72,404,1048,404,LN)
    for i,(n,pth,tk,sts,need,when) in enumerate(WS):
        y=404+68*i; tx(80,y+40,n,14,T,600)
        for j,m in enumerate(('CP','CC','CX')): mini(520+130*j,y+34,m,sts[j])
        tx(900,y+40,str(need),14,T if need else T3,600 if need else 400,'middle'); tx(1048,y+40,str((2,0,1,1)[i]),14,T2,400,'end'); line(72,y+68,1048,y+68,LN)
    tx(72,700,'Handled: stops the overseer answered from the mind today, without asking you.',11.5,T3)
    frame(['Everything'],0,0,lane=LANE,dots=(0,),comp={'to':('mind','The mind  ·  everything'),'ph':'Ask across every workspace','deliver':'Answers now'}); ws_panel(); end('presence-2-grid')
def hm(t): return f'{13+int(t)//60}:{int(t)%60:02d}'
def timeline_lanes():
    begin(); head('Timeline','shop','3 sessions  ·  2 tasks  ·  2 deliveries  ·  1 overlap'); x0,x1,t0,t1,now=260,1040,50,74,71.5
    X=lambda t: x0+(t-t0)/(t1-t0)*(x1-x0)
    for t in range(50,75,5): line(X(t),168,X(t),690,LN,1,'2 5'); mono(X(t),160,hm(t),11,T3,'middle')
    rows={}; y=196
    for task,lanes_ in [('checkout retry',[('CC','Claude Code 1','work',[(58,61.6),(62,66),(66.5,71.5)]),('CP','Copilot 3','wait',[(66,67.6),(67.8,69.2),(69.3,70)])]),('invoice export',[('CX','Codex 2','rest',[(51,55),(55.5,60),(61,66)])])]:
        rect(72,y-9,18,10,'none',T2,1.25,5); tx(98,y,task,12.5,T,600); y+=52
        for (m,nm,stt,bars) in lanes_:
            rows[m]=y; disc(84,y,m); tx(100,y+4.5,nm,12.5,T); sg(236,y,stt,HUE[m]); line(x0,y,x1,y,LN)
            for (s,e) in bars: rect(X(s),y-11,X(e)-X(s),22,HUE[m],HUE[m],1.25,4,fo=0.22)
            y+=92
        y+=30
    rect(X(66.6),rows['CC']-22,X(68.4)-X(66.6),rows['CP']-rows['CC']+44,'url(#hatch)',T2,1,4,'4 3',op=0.55); mono(X(67.5),rows['CC']-30,'RetryPolicy.cs',10.5,T2,'middle')
    nd('dec',X(62),rows['CC'],author='CC'); tx(X(62),rows['CC']-22,'D-12',11.5,T,600,'middle')
    path(f"M {X(62)+8} {rows['CC']+10} C {X(64)} {rows['CC']+70}, {X(68)} {rows['CP']-60}, {X(69.5)-6} {rows['CP']-8}",BLUE,2); circ(X(69.5),rows['CP'],5,G,BLUE,2)
    path(f"M {X(62)+4} {rows['CC']+14} C {X(62.5)} {rows['CX']-90}, {X(64)} {rows['CX']-50}, {X(65)-4} {rows['CX']-9}",AQUA,2); circ(X(65),rows['CX'],5,G,AQUA,2)
    diamond(X(70),rows['CP'],7,stroke=WARN,sw=1.5,fill=WARN,fo=0.28); rect(X(70)+8,rows['CP']-2,X(now)-X(70)-8,4,WARN,rx=2); tx(X(now)-8,rows['CP']+28,'waiting on you',11,T3,400,'end')
    tx(X(66),rows['CX']+26,'said done 14:06',11,T3); line(X(now),150,X(now),690,T,1.25); tx(X(now)+6,160,'now',11,T,600)
    tx(72,740,'A bar is a turn. A curve is a decision given to another session. The striped band is two agents on one file.',11.5,T3)
    frame(['Everything','shop'],2,0,lane=LANE,dots=(2,),comp=MIND)
    y=insp('dec','Delivery','G-31','D-12 was given to Copilot','At 14:09 the overseer returned D-12 to Copilot when it asked about the retry policy.',[('From','Claude Code  ·  session 1  ·  14:02','CC'),('To','Copilot  ·  session 3  ·  14:09','CP'),('Via','The overseer, answering at a stop','text'),('Cited','Not yet. Copilot has not named D-12 in its output.','text')])
    acts(y,[('Canvas','o'),('Memory','o')],'Show in'); end('timeline-1-lanes')
def timeline_session():
    begin(); head('Timeline  ·  session','Copilot  ·  session 3','3 turns  ·  6 tool calls  ·  waiting on you since 14:10'); x0,x1,t0,t1,now=110,1040,66,72,71.5; yl=400
    X=lambda t: x0+(t-t0)/(t1-t0)*(x1-x0)
    for t in range(66,73): line(X(t),190,X(t),620,LN,1,'2 5'); mono(X(t),182,hm(t),11,T3,'middle')
    line(x0,yl,x1,yl,LN)
    for i,(s,e) in enumerate([(66,67.6),(67.8,69.2),(69.3,70)]):
        rect(X(s),yl-22,X(e)-X(s),44,BLUE,BLUE,1.5,6,fo=0.2); tx(X(s)+10,yl-30,f'Turn {i+1}',11.5,T2)
        if i==1: rect(X(s)-5,yl-27,X(e)-X(s)+10,54,'none',T,2,9)
    for i,(t,lab) in enumerate([(66.25,'read PaymentClient.cs'),(66.7,'read RetryPolicy.cs'),(67.25,'run tests: 1 failed'),(68.1,'edit PaymentClient.cs'),(68.75,'run tests: 1 failed'),(69.55,'recall: retry policy')]):
        yy=yl+62+24*(i%3); rect(X(t)-5,yl-5,10,10,G,BLUE,1.75,2); line(X(t),yl+7,X(t),yy-12,E,1); mono(X(t)+(4 if i==5 else -4),yy,lab,10.5,T2,'end' if i==5 else 'start')
    nd('fact',X(66.05),yl-78,'Gateway limit','given at the start'); line(X(66.05),yl-64,X(66.05),yl-24,E,1)
    nd('dec',X(69.75),yl-98,'D-12  Retry with backoff','given 14:09, by the overseer',author='CC',lf=T); line(X(69.75),yl-82,X(69.75),yl-24,BLUE,1.5)
    diamond(X(70),yl,8,stroke=WARN,sw=1.5,fill=WARN,fo=0.28); rect(X(70)+10,yl-2,X(now)-X(70)-10,4,WARN,rx=2)
    line(X(now),176,X(now),620,T,1.25); tx(X(now)-6,170,'now',11,T,600,'end')
    rect(X(70)+14,yl+40,316,54,R,LS,1,6); sg(X(70)+32,yl+60,'wait'); tx(X(70)+48,yl+64.5,'Which retry policy should PaymentClient use?',12.5,T); tx(X(70)+48,yl+82,'Asked at 14:10. The session is held.',11,T3)
    frame(['Everything','shop','checkout retry','Copilot 3'],2,1,lane=LANE,dots=(2,),comp={'to':('CP','Copilot  ·  session 3'),'note':'held','ph':'Reply to its question','deliver':'Answers its question now, in place'})
    thread([('sep','Copilot  ·  session 3  ·  turn 2 of 3'),('you','','14:06','Add retries to PaymentClient and make the checkout test pass.'),('tool','read PaymentClient.cs, RetryPolicy.cs'),('tool','run CheckoutTests: 1 failed'),('sep',''),('hl',148),
            ('agent','CP','14:07','The test fails on the fourth attempt. I am changing PaymentClient to retry.'),('tool','edit PaymentClient.cs'),('tool','run CheckoutTests: 1 failed'),('sep',''),('sep',''),
            ('agent','CP','14:10','Which retry policy should PaymentClient use? RetryPolicy.cs has a fixed wait, and the mind holds a newer decision about backoff.'),('gate','Waiting on you','1:30')])
    end('timeline-2-session')
def timeline_everything():
    begin(); head('Timeline','Everything','One lane for each workspace, today'); x0,x1=260,1040; X=lambda hh: x0+(hh-9)/(15-9)*(x1-x0)
    for hh in range(9,16): line(X(hh),168,X(hh),560,LN,1,'2 5'); mono(X(hh),160,f'{hh}:00',11,T3,'middle')
    data={'shop':[('CP',[(13.9,14.19)]),('CC',[(9.4,10.6),(13.95,14.19)]),('CX',[(11.2,12.1),(13.83,14.1)])],'ledger-api':[('CP',[(9.1,9.9),(13.2,14.19)]),('CX',[(10.2,11.4)])],'docs-site':[('CP',[(9.6,9.9)]),('CC',[(9.7,10.1)])],'infra':[('CC',[(11.6,12.15)])]}
    for i,(n,segs) in enumerate(data.items()):
        y=220+84*i; tx(72,y+4,n,14,T,600); line(x0,y,x1,y,LN)
        for (m,ss) in segs:
            dy={'CP':-10,'CC':-2,'CX':6}[m]
            for (s,e) in ss: rect(X(s),y+dy,X(e)-X(s),4,HUE[m],rx=2)
    diamond(X(14.17),210,6,stroke=WARN,sw=1.5,fill=WARN,fo=0.28); tx(X(14.17)-10,196,'waiting on you',11,T3,400,'end')
    sg(X(12.15)+12,220+84*3-2,'stall'); tx(X(12.15)+26,220+84*3+2,'stalled, then handled by the overseer',11,T3)
    line(X(14.19),150,X(14.19),560,T,1.25); tx(X(14.19)+6,160,'now',11,T,600)
    tx(72,600,'Each trace is one agent, in its hue. Go in to a workspace to see its sessions.',11.5,T3)
    frame(['Everything'],2,0,lane=LANE,dots=(2,),comp={'to':('mind','The mind  ·  everything'),'ph':'Ask across every workspace','deliver':'Answers now'}); ws_panel(); end('timeline-3-everything')
ROWS=[('dec','D-12','Retry payments with backoff','CC','declared','2 sessions','active','14:02'),('dec','D-9','Retry three times, with a fixed wait','CP','declared','1 session','superseded','yesterday'),('fact','F-3','Gateway limit: 5 calls a second','CP','observed','3 sessions','active','13:58'),('dec','D-11','Use Postgres for the session store','CC','declared','2 sessions','active','Monday'),('fact','F-7','CheckoutTests need the payment stub','CX','observed','1 session','active','Monday'),('task','T-1','checkout retry','CP','declared','','open','14:06'),('task','T-2','invoice export','CX','declared','','said done','13:50'),('dec','D-4','One commit for each reviewed change','you','declared','3 sessions','active','2 Nov'),('fact','F-2','CI runs on Windows and Linux','CP','derived','2 sessions','active','2 Nov'),('dec','D-10','Refunds bypass the retry loop','CC','declared','0 sessions','provisional','14:08'),('fact','F-9','InvoiceExporter reads RetryPolicy','CX','derived','1 session','active','13:55')]
def icon(k,x,y,dash=''):
    if k=='dec': diamond(x,y,7,stroke=T2,sw=1.25,fill='none',dash=dash)
    elif k=='fact': star(x,y,7.5,stroke=T2,sw=1.25,fill='none')
    else: rect(x-9,y-5,18,10,'none',T2,1.25,5)
def memory_list():
    begin(); head('Memory','Workspace mind  ·  shop','24 items in .mind/  ·  9 decisions  ·  11 facts  ·  4 tasks'); x=72
    for i,lb in enumerate(['All  24','Decisions  9','Facts  11','Tasks  4']):
        w_=tw(lb,12.5,500)+24; rect(x,146,w_,28,PR if i==0 else 'none',LN if i else 'none',1,14); tx(x+w_/2,164.5,lb,12.5,T if i==0 else T2,500,'middle'); x+=w_+8
    rect(1010,152,30,16,PR,LS,1,8); circ(1019,160,5,T3); tx(1000,164.5,'Show superseded',12,T2,400,'end'); rect(1011,152,30,16,'none',T,1.25,8); circ(1032,160,5,T)
    for (x,t,an) in [(106,'Id','start'),(160,'Item','start'),(560,'Source','start'),(706,'Basis','start'),(800,'Given to','start'),(892,'Status','start'),(1048,'Updated','end')]: cap(x,206,t,anchor=an)
    line(72,216,1048,216,LN)
    for i,(k,idt,title,m,basis,gv,stt,when) in enumerate(ROWS):
        y=216+38*i
        if i==0: rect(60,y+1,1000,36,PR,'none',0,6); rect(60,y+5,2.5,28,T)
        old=(stt=='superseded'); c=T3 if old else T
        icon(k,84,y+19,'3 2' if stt=='provisional' else ''); mono(106,y+23,idt,11.5,T3); tx(160,y+23.5,title,13,c,600 if i==0 else 400)
        if m=='you': circ(569,y+19,9,G,T,1.75); tx(586,y+23,'You',12,T2)
        else: disc(569,y+19,m); tx(586,y+23,NAME[m],12,T2)
        if basis=='observed': circ(711,y+19,4,T2)
        elif basis=='declared': circ(711,y+19,4,'none',T2,1.25)
        else: circ(711,y+19,4,'none',T2,1.25,'2 2')
        tx(723,y+23,basis,12,T2); tx(800,y+23,gv,12,T2); tx(892,y+23,stt,12,T3 if old else T2); tx(1048,y+23,when,11.5,T3,400,'end'); line(72,y+38,1048,y+38,LN,op=0.6)
    tx(72,662,'Basis: a filled dot was observed by a hook or the engine, a ring was declared by an agent or a person, a dashed ring was derived.',11.5,T3)
    frame(['Everything','shop'],3,0,lane=LANE,dots=(1,),comp={'to':('mind','The mind'),'ph':'Ask, or write Decision: to record one','deliver':'Answers now'})
    y=insp('dec','Decision','D-12','Retry payments with backoff','Retry failed payment calls up to five times, doubling the wait each time.',[('Source','Claude Code  ·  session 1  ·  14:02','CC'),('Basis','Declared, by an agent','text'),('File','.mind/Decision/D-12.md','mono')])
    y=given(y,'Given to  ·  2',[('CP','Copilot  ·  session 3','14:09  ·  overseer'),('CX','Codex  ·  session 2','14:05  ·  recall')]); acts(y+6,[('Correct','p'),('Pin','o'),('Retract','x')]); end('memory-1-list')
def memory_correct():
    begin(); head('Memory  ·  correcting','D-12  Retry payments with backoff','Your correction becomes D-13, which supersedes D-12')
    rect(72,150,470,226,P,LN,1,6); cap(92,178,'Was'); y=200
    for ln in wrap('Retry failed payment calls up to five times, doubling the wait each time.',430,13): tx(92,y,ln,13,T3,deco='line-through'); y+=19
    cap(92,y+14,'Now'); rect(92,y+24,430,54,R,T,2,6); para(104,y+46,'Retry up to five times with backoff. Refunds retry at most three times.',410,13,T,19)
    sx=[104,214,324,434]; line(104,348,434,348,LN,2); line(104,348,324,348,T,2)
    for i,(xx,lb) in enumerate(zip(sx,['Proposed','Sent','Accepted','Seen'])): circ(xx,348,5.5,T if i<3 else G,T,1.75); tx(xx,366,lb,11,T2 if i<3 else T3,400,'middle')
    rect(566,150,482,226,P,LN,1,6); cap(586,178,'Still working from D-12  ·  1 session'); mono(1028,178,'one query, 0.74 ms',10.5,T3,'end')
    disc(595,206,'CX'); tx(612,210.5,'Codex  ·  session 2',13,T,600); tx(1028,210.5,'given 14:05, by recall',11.5,T3,400,'end'); tx(612,232,'Changed two files while holding it:',12,T2)
    nd('file',620,254,'InvoiceExporter.cs',ml=True); nd('file',620,278,'RetryPolicy.cs',ml=True); x=btn(586,304,'Tell Codex','p'); btn(x,304,'Open the session','o')
    disc(595,356,'CP'); tx(612,360.5,'Copilot  ·  session 3',12.5,T2); tx(1028,360.5,'no change since 14:09  ·  receives D-13 at its next stop',11,T3,400,'end')
    rect(72,400,976,300,P,LN,1,6); cap(92,428,'In the pull request'); cols=[(92,'.mind/Decision/D-13.md',['+ ---','+ id: D-13','+ status: active','+ question: retry-policy','+ by: you','+ ---','+ Retry up to five times with backoff.','+ Refunds retry at most three times.','+ Supersedes [[D-12]]']),(590,'.mind/Decision/D-12.md',['  ---','  id: D-12','- status: active','+ status: superseded','  question: retry-policy','  by: claude-code','  ---','  Retry failed payment calls up to five times,','  doubling the wait each time.'])]
    for (x,fn,lns) in cols:
        mono(x,456,fn,11.5,T)
        for i,ln in enumerate(lns):
            yy=482+22*i; sgn=ln[0]
            if sgn in '+-': rect(x-6,yy-14,440,20,GOOD if sgn=='+' else CRIT,rx=3,fo=0.12); mono(x,yy,sgn,11,GOOD if sgn=='+' else CRIT)
            mono(x+16,yy,ln[2:],11,T2)
    frame(['Everything','shop'],3,1,lane=LANE,dots=(1,),comp={'to':('CX','Codex  ·  session 2'),'text':'D-12 was corrected by D-13: refunds retry at most three times. Please review both files.','deliver':'It is resting: this starts a new turn'})
    thread([('sep','Codex  ·  session 2  ·  task invoice export'),('agent','CX','14:06','The export is done. I reused the retry loop from D-12 in InvoiceExporter.'),('over','','14:14','D-12 was corrected at 14:14. This session changed two files while it held the old decision.')]); end('memory-2-correct')
def memory_you():
    begin(); head('Memory','Your mind and your harnesses','14 personal items  ·  3 harnesses  ·  kept in the home store'); cap(72,172,'Your mind'); line(72,182,540,182,LN)
    for i,(k,t,s) in enumerate([('dec','One commit for each finished task','held in 3 workspaces  ·  overridden in shop by D-4'),('dec','Run the tests before saying done','held in 4 workspaces'),('fact','Records suit our DTOs better than classes','held in 2 workspaces  ·  proposed for promotion'),('dec','Ask before any database migration','a standing instruction to the overseer'),('fact','Small pull requests get reviewed the same day','held in 3 workspaces')]):
        y=182+60*i
        if i==0: rect(60,y+1,492,58,PR,'none',0,6); rect(60,y+7,2.5,46,T)
        icon(k,86,y+24); tx(106,y+26,t,13,T,600 if i==0 else 400); tx(106,y+45,s,11.5,T3); line(72,y+60,540,y+60,LN,op=0.6)
    cap(580,172,'Harnesses'); line(580,182,1048,182,LN)
    for i,(m,lv,f1,f2) in enumerate([('CP',3,'One hook file serves the CLI, VS Code and the app','A session started through the SDK can be steered'),('CC',2,'Its stop hook says when it already continued a turn','Reads CLAUDE.md, which imports AGENTS.md'),('CX',2,'Project hooks load only in a trusted project','No event for a typed question: read the last message')]):
        y=196+150*i; rect(580,y,468,136,P,LN,1,6); disc(602,y+26,m,11); tx(622,y+31,NAME[m],14,T,600); x=760
        for j,lb in enumerate(('Tools','Lifecycle','Levers')):
            on=j<lv; w_=tw(lb,11.5,500)+20; rect(x,y+14,w_,24,'none',T2 if on else LN,1,12,'' if on else '3 3'); tx(x+w_/2,y+30,lb,11.5,T if on else T3,500,'middle'); x+=w_+8
        star(602,y+68,6.5,stroke=T2,sw=1.25,fill='none'); tx(622,y+72.5,f1,12.5,T2); star(602,y+100,6.5,stroke=T2,sw=1.25,fill='none'); tx(622,y+104.5,f2,12.5,T2)
    frame(['Everything'],3,0,st={'CP':'rest','CC':'rest','CX':'rest'},comp={'to':('over','The overseer'),'ph':'Give a standing instruction','deliver':'Kept in your mind and listed here'})
    y=insp('dec','Personal  ·  habit','P-3','One commit for each finished task','Recorded in three workspaces before it was promoted. You approved the promotion on 2 November.',[('Instances','shop  ·  ledger-api  ·  docs-site','text'),('Overridden','In shop, by D-4: one commit for each reviewed change.','text'),('Reaches an agent as','A recall result marked personal. It never enters .mind/.','text')])
    acts(y,[('Correct','p'),('Retract','x')]); end('memory-3-you')
for f in (presence_list,presence_grid,timeline_lanes,timeline_session,timeline_everything,memory_list,memory_correct,memory_you): f()
print('b done')
