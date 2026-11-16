import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
LANE=[('CP','Which retry policy should PaymentClient use?','0:42',[("Use the overseer's draft",'d'),('Open','o')])]
def canvas(mode):
    cx,cy=572,412; dim=0.28 if mode=='ask' else 1
    circ(cx,cy,178,'none',LN,1.25,'3 6')
    for (x1,y1,x2,y2) in [(470,414,528,362),(552,362,612,424),(620,442,572,494),(628,438,672,476),(552,340,632,304),(478,310,528,344),(504,460,478,414)]: line(x1,y1,x2,y2,E,1,op=dim)
    line(268,412,394,412,LN); line(862,256,722,328,LN); line(862,566,724,500,LN)
    nd('task',470,401,'checkout retry',op=dim); nd('fact',468,302,'Gateway limit',op=dim); nd('fact',500,470,op=dim)
    nd('file',620,432,'PaymentClient.cs',ml=True,op=dim); nd('file',680,482,'RetryPolicy.cs',ml=True,op=dim); nd('file',566,502,'CheckoutTests.cs',ml=True,op=dim)
    if mode=='replay': nd('dec',642,298,'D-9  Retry three times')
    else: nd('dec',642,298,'D-9  superseded',op=dim,lf=T3)
    if mode=='wait':
        nd('evt',696,394,stroke=ORANGE); line(688,400,629,427,ORANGE,1.25)
        path('M 864 250 C 800 300, 760 350, 704 390',ORANGE,1.75)
        nd('dec',540,350,'D-12  Retry with backoff','decision  ·  declared',sel=True,author='CC',lf=T)
        path('M 520 352 C 440 330, 350 360, 270 398',BLUE,2)
        for (px,py) in [(470,341),(396,349),(322,371)]: circ(px,py,3,BLUE)
        agent(236,412,'CP','wait','waiting on you  ·  0:42'); agent(892,238,'CC','work','working  ·  turn 6'); agent(892,586,'CX','rest','resting')
        ohex(120,700,20); tx(150,697,'Overseer',12,T2,500); tx(150,713,'drafted 1 answer',11,T3)
    elif mode=='ask':
        agent(236,412,'CP','rest','resting',op=0.5); agent(892,586,'CX','rest','resting',op=0.5); agent(892,238,'CC','rest','session 1')
        pts=[(566,502),(620,432),(696,394),(866,252),(554,347)]
        path('M '+' L '.join(f'{x} {y}' for x,y in pts),T,3)
        nd('file',566,502,'CheckoutTests.cs',ml=True,lf=T); line(552,516,560,524,CRIT,2); line(560,516,552,524,CRIT,2)
        nd('file',620,432,'PaymentClient.cs',ml=True,lf=T); nd('evt',696,394,stroke=ORANGE); tx(712,390,'C-41',11.5,T,600)
        nd('dec',540,350,'',sel=True,author='CC'); tx(430,330,'D-12  Retry with backoff',12.5,T,600,'middle')
        for i,(x,y) in enumerate([(540,520),(596,414),(680,372),(836,222),(566,318)]): circ(x,y,9,T); tx(x,y+4,str(i+1),11,G,700,'middle')
        rect(72,640,470,34,R,LN,1,6); mono(86,661.5,'PROFILE',11,T); mono(150,661.5,'5 hops  ·  14 rows scanned  ·  0.7 ms',11,T2)
    else:
        nd('dec',540,350,'D-12  Retry with backoff','being written  ·  14:02:28',author='CC',lf=T); diamond(540,350,22,stroke=ORANGE,sw=1.5,fill='none',dash='4 3')
        path('M 862 250 C 800 236, 690 236, 560 336',ORANGE,2)
        for (px,py) in [(806,243),(737,250),(653,279)]: circ(px,py,3,ORANGE)
        agent(236,412,'CP','work','working  ·  turn 2'); agent(892,238,'CC','work','working  ·  turn 4'); agent(892,586,'CX','work','working  ·  turn 3')
def now_waiting():
    begin(); head('Workspace now','shop','3 agents  ·  2 tasks  ·  1 waiting on you'); canvas('wait')
    frame(['Everything','shop'],1,1,lane=LANE,dots=(1,),comp={'to':('CP','Copilot  ·  session 3'),'note':'held','text':'Use D-12, and keep the cap at five retries.','deliver':'Answers its question now, in place'})
    thread([('sep','Copilot  ·  session 3  ·  task checkout retry'),('you','','14:06','Add retries to PaymentClient and make the checkout test pass.'),('tool','read PaymentClient.cs, RetryPolicy.cs'),('tool','run CheckoutTests: 1 failed'),('sep',''),
            ('agent','CP','14:10','Which retry policy should PaymentClient use? RetryPolicy.cs has a fixed wait, and the mind holds a newer decision about backoff.'),('gate','Waiting on you','0:42'),
            ('over','','draft','Use D-12: retry with backoff, at most five attempts. Recorded by Claude Code in session 1 at 14:02.',[('Send this draft','d'),('Edit','o')])])
    end('now-1-waiting')
def now_ask():
    begin(); head('Workspace now','shop','A question to the mind, answered as a path'); canvas('ask')
    frame(['Everything','shop'],1,1,st={'CP':'rest','CC':'rest','CX':'rest'},comp={'to':('mind','The mind'),'ph':'Ask a question, or type MATCH','deliver':'Answers now, as a path on the canvas'})
    y=thread([('sep','The mind  ·  workspace shop'),('you','','14:12','Why is CheckoutTests.Retry_gives_up failing?'),
            ('mind','','0.7 ms','It fails since change C-41 to PaymentClient.Charge, made by Claude Code in session 1. That change follows decision D-12, which raised the retry cap to five. The test still expects three.'),
            ('code',['MATCH (t:Test {name: $test})-[:COVERS]->(m)','      <-[:TOUCHES]-(c:Change)','      <-[:PRODUCED]-(s:Session)','MATCH (s)-[:MADE]->(d:Decision)-[:ABOUT]->(m)','RETURN t, m, c, s, d'])])
    x=btn(1100,y-4,'Edit the query','o',28); btn(x,y-4,'Show in timeline','o',28)
    end('now-2-ask-the-mind')
def now_task():
    begin(); head('Workspace now  ·  task','checkout retry','2 sessions  ·  1 decision  ·  1 open question  ·  3 files')
    for (x1,y1,x2,y2) in [(564,228,564,314),(554,340,508,506),(574,340,634,544),(500,534,430,590),(540,222,412,292)]: line(x1,y1,x2,y2,E,1)
    line(284,430,470,430,LN); line(832,430,660,430,LN)
    nd('task',564,214,'checkout retry',sel=True,lf=T)
    nd('dec',564,330,'D-12  Retry with backoff','decision  ·  declared',author='CC',lf=T)
    diamond(400,300,13,stroke=T2,sw=1.5,fill=G,dash='4 3'); tx(380,297,'Open question',12,T,400,'end'); tx(380,313,'Retry cap for refunds?',11,T3,400,'end')
    nd('file',500,520,'',ml=True); mono(484,524,'PaymentClient.cs',11,T2,'end'); nd('file',640,560,'',ml=True); arc(640,560,15,95,265,BLUE,3); arc(640,560,15,275,85,ORANGE,3)
    mono(664,558,'RetryPolicy.cs',11,T2); tx(664,574,'2 agents, 4 minutes apart',11,T3)
    nd('file',420,600,'CheckoutTests.cs',ml=True)
    nd('evt',560,476,stroke=ORANGE); line(553,482,508,514,ORANGE,1.25); nd('evt',700,512,stroke=BLUE); line(694,518,652,552,BLUE,1.25)
    path('M 848 452 C 770 520, 620 470, 510 514',ORANGE,1.75); tx(760,476,'claim',11,T3)
    path('M 850 478 C 760 790, 380 790, 286 484',T2,1.5,'6 5'); poly('286,484 282,498 295,493',T2,T2,1); tx(566,728,'hand-off  ·  tests',11.5,T3,400,'middle')
    agent(236,430,'CP','wait','waiting on you  ·  0:42'); agent(892,430,'CC','work','working  ·  turn 6')
    frame(['Everything','shop','checkout retry'],1,0,lane=LANE,dots=(1,),comp={'to':('task','checkout retry  ·  2 sessions'),'ph':'Leave a note for both sessions','deliver':'Each session receives it at its next stop'})
    y=insp('task','Task','T-1','checkout retry','Make payment calls retry safely, and make the checkout tests pass.',[('Said done or checked','Not said done. Tests last ran at 14:09: 1 failed.','text')])
    y=given(y,'Sessions  ·  2',[('CP','Copilot  ·  session 3','waiting on you'),('CC','Claude Code  ·  session 1','working')])
    line(1100,y+6,1420,y+6,LN); cap(1100,y+30,'Decisions and open questions'); diamond(1107,y+50,6,stroke=T2,sw=1.25,fill='none'); tx(1124,y+54.5,'D-12  Retry with backoff',12.5,T)
    diamond(1107,y+78,6,stroke=T2,sw=1.25,fill='none',dash='3 2'); tx(1124,y+82.5,'Retry cap for refunds?',12.5,T); acts(y+104,[('Hand off','o'),('Lock','o'),('Promote','o')])
    end('now-3-task')
def now_session():
    begin(); head('Workspace now  ·  session','Claude Code  ·  session 1','Started 13:58  ·  turn 6  ·  working')
    cols=[(470,'Given  ·  3'),(690,'Read  ·  5'),(900,'Changed  ·  2')]
    for (x,t) in cols: cap(x-10,214,t); line(x-10,224,x+150,224,LN)
    for yy in (262,322,382): line(346,430,452,yy,LN)
    nd('fact',470,262,'Gateway limit','at session start  ·  13:58'); nd('dec',470,322,'D-9  Retry three times','given 13:58  ·  superseded 14:02',lf=T3); nd('dec',470,382,'D-12  Retry with backoff','written here  ·  14:02',author='CC',lf=T)
    for i,f in enumerate(['PaymentClient.cs','RetryPolicy.cs','CheckoutTests.cs','GatewayOptions.cs','README.md']): nd('file',690,262+48*i,f,ml=True)
    nd('evt',900,262,'C-41  PaymentClient.Charge','14:03  ·  18 added, 4 removed',stroke=ORANGE); nd('evt',900,322,'C-42  RetryPolicy.cs','14:07  ·  9 added, 9 removed',stroke=ORANGE)
    line(890,262,826,262,ORANGE,1.25); line(890,321,812,311,ORANGE,1.25)
    path('M 340 452 C 460 560, 600 520, 680 270',ORANGE,1.75); tx(470,548,'claim on PaymentClient.cs',11,T3)
    cap(890,400,'Asked  ·  0'); tx(890,422,'No gate in this session',11.5,T3)
    agent(290,430,'CC','work','',r=40,name=False)
    frame(['Everything','shop','checkout retry','Claude Code 1'],1,0,lane=LANE,dots=(1,),comp={'to':('CC','Claude Code  ·  session 1'),'ph':'Leave a note','deliver':'It is working: the note arrives at its next stop'})
    y=insp('CC','Session','S-1','Claude Code  ·  session 1','Task: checkout retry. Add retries to PaymentClient.',[('Attached at','Tools and lifecycle','text'),('Worktree and branch','../shop-retry  ·  feat/retry','mono'),('Last seen','14:11:30, two seconds ago','text'),('Transcript','Kept by Claude Code. Constellate holds a pointer and the first line of each turn.','text')])
    acts(y,[('Hold','o'),('Pin an item','o'),('Hand off','o')])
    end('now-4-session')
def now_replay():
    begin(); head('Workspace now  ·  replay','shop','As it was at 14:02:30: Claude Code is recording D-12'); canvas('replay')
    rect(72,140,452,30,R,LS,1,6); circ(88,155,3.5,'none',T2,1.25); tx(100,159.5,'Replay  ·  read-only until you return to live',12.5,T)
    frame(['Everything','shop'],1,0,st={'CP':'work','CC':'work','CX':'work'},mode='replay',clock='14:02:30',handle=0.42,comp={'to':('mind','The mind'),'off':True,'ph':'Replay is read-only. Return to live to send.','deliver':'Acts and messages are off in replay'})
    y=insp('dec','Decision','D-12','Retry payments with backoff','As it stood at 14:02:30. The text was still being written.',[('Source','Claude Code  ·  session 1  ·  14:02','CC'),('Basis','Declared, by an agent','text'),('Given to','Nobody yet. Copilot receives it at 14:09.','text')])
    line(1100,y,1420,y,LN); cap(1100,y+24,'Acts'); x=1100
    for lb in ('Correct','Pin','Retract'): x=btn(x,y+36,lb,'off')
    end('now-5-replay')
for f in (now_waiting,now_ask,now_task,now_session,now_replay): f()
print('a done')
