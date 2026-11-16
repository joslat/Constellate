import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
# Settings and runs: a workflow run on the canvas and on the timeline, and the session sheet for three harnesses.
ST={'CP':'work','CC':'work','CX':'rest'}; RUN0=12.4; NOW=21.4
COMP={'to':('CC','Claude Code  ·  session 2'),'ph':'Leave a note','deliver':'It is working: the note arrives at its next stop'}
def sim():
    # one run, shared by both views: 1 agent finds the files, 24 audit them, at most 16 at once
    ag=[{'id':1,'ph':0,'s':RUN0,'e':13.3,'st':'done'}]; free=[13.5]*16
    for i in range(24):
        k=min(range(16),key=lambda j:free[j]); s=free[k]; d=2.1 if i==6 else 3.2+((i*37)%11)*0.55; e=s+d; free[k]=e+0.05
        ag.append({'id':i+2,'ph':1,'s':s,'e':e,'st':'fail' if i==6 else ('done' if e<=NOW else 'work')})
    return ag
def mini(x,y,st,hue=ORANGE,r=6.5):
    if st=='done': poly(hexpts(x,y,r),hue,hue,1.25,1,0.62)
    elif st=='work': poly(hexpts(x,y,r),hue,hue,1.75,1,0.12); circ(x,y,1.7,hue)
    elif st=='fail': poly(hexpts(x,y,r),G,CRIT,1.5); line(x-2.6,y-2.6,x+2.6,y+2.6,CRIT,1.4); line(x+2.6,y-2.6,x-2.6,y+2.6,CRIT,1.4)
    else: poly(hexpts(x,y,r),'none',LS,1,0.6)
def now_workflow():
    ag=sim(); A=[g for g in ag if g['ph']==1]; nd_=sum(g['st']=='done' for g in A); nw=sum(g['st']=='work' for g in A); nf=sum(g['st']=='fail' for g in A)
    begin(); head('Workspace now  ·  session','Claude Code  ·  session 2','Started 14:09  ·  turn 2  ·  running a workflow since 14:12')
    px,py=186,452; bx,by,bw,bh=312,196,716,424
    nd('task',px,py-118,'route audit'); line(px,py-104,px,py-60,LN)
    rect(bx,by,bw,bh,P,LN,1,10,fo=0.6); line(px+58,py,bx,py,ORANGE,1.5)
    cap(bx+22,by+30,'Run  ·  workflow'); mono(bx+bw-22,by+30,'R-3',11.5,T3,'end')
    tx(bx+22,by+57,'audit-routes',17,T,600); tx(bx+34+tw('audit-routes',17,600),by+57,'the plan is held by a script',12.5,T3)
    tx(bx+bw-22,by+57,f'{nw} working  ·  16 allowed at once',12,T2,400,'end'); line(bx,by+78,bx+bw,by+78,LN)
    cols=[(bx+22,150,'Phase 1','Find routes','1 of 1 finished',1.0),(bx+204,296,'Phase 2','Audit',f'{nd_} of 24 finished  ·  {nf} failed',nd_/24),(bx+534,160,'Phase 3','Verify','Not started',0)]
    for (x,w_,c,t,s,f) in cols:
        cap(x,by+106,c); tx(x,by+128,t,14,T,600); tx(x,by+147,s,11.5,T3); rect(x,by+158,w_,3,LN,rx=1.5)
        if f>0: rect(x,by+158,w_*f,3,ORANGE,rx=1.5)
    for xx in (bx+187,bx+517): tx(xx,by+128,'›',15,T3,400,'middle')
    gy=by+190; mini(cols[0][0]+7,gy,'done')
    for i,g in enumerate(A): mini(cols[1][0]+7+(i%12)*24.4,gy+(i//12)*24,g['st'])
    tx(cols[2][0],gy+4,'One agent per finding,',11.5,T3); tx(cols[2][0],gy+21,'once Audit ends',11.5,T3)
    ly=gy+70; cap(bx+22,ly,'Working now'); work=[g for g in A if g['st']=='work'][:3]
    rows=[(f"a-{work[0]['id']:02d}",'src/routes/orders/export.ts','read, then grep requireAuth','work'),(f"a-{work[1]['id']:02d}",'src/routes/admin/users.ts','read','work'),(f"a-{work[2]['id']:02d}",'src/routes/webhooks/stripe.ts','read  ·  14 tool calls','work'),('a-08','src/routes/legacy/upload.ts','failed  ·  stalled on all six attempts','fail')]
    for i,(n,f,d,st) in enumerate(rows):
        yy=ly+28+25*i; mini(bx+29,yy-4,st,r=5.5); mono(bx+46,yy,n,11.5,T2); mono(bx+92,yy,f,11.5,T); tx(bx+106+tw(f,11.5,400,'m'),yy,d,11.5,T3)
    lx=bx+22; yy=by+bh-20
    for (st,lab) in [('done','finished'),('work','working'),('wait','not started'),('fail','failed')]: mini(lx+6,yy-4,st,r=5.5); tx(lx+20,yy,lab,11.5,T3); lx+=34+tw(lab,11.5)
    cap(bx+22,658,'Found so far  ·  2')
    nd('fact',bx+34,694,'F-31  /orders/export has no auth check','found by a-05  ·  waits for Verify',author='CC'); nd('fact',bx+372,694,'F-32  /admin/users checks the role after the query','found by a-12  ·  waits for Verify',author='CC')
    tx(bx+22,748,'Each finding keeps a line back to its agent. Verify decides which ones enter the mind.',12,T3)
    agent(px,py,'CC','work','',r=40,name=False); poly(hexpts(px,py,47),'none',ORANGE,1,0.8)
    tx(px,py+86,'session 2',13,T,600,'middle'); tx(px,py+104,'orchestrating',11.5,T3,400,'middle')
    frame(['Everything','shop','route audit','Claude Code 2'],1,0,st=ST,clock='14:21:24',comp=COMP)
    y=insp('CC','Run','R-3','audit-routes','A workflow that Claude Code session 2 started at 14:12. Claude wrote the script and its runtime runs the agents in the background.',
        [('Asked by','You, in its terminal: ultracode: audit every route handler under src/routes/ for missing auth checks','text'),('Running with','opus[1m]  ·  xhigh  ·  ask','mono'),('Seen through','The Workflow tool call, and the hooks for sub-agent start and stop','text')])
    line(1100,y,1420,y,LN); cap(1100,y+24,'Phases'); y+=46
    for (n,t,c) in [('1','Find routes','1 of 1'),('2','Audit',f'{nd_} of 24'),('3','Verify','not started')]: mono(1100,y,n,12,T3); tx(1122,y,t,12.5,T); tx(1420,y,c,11.5,T3,400,'end'); y+=26
    y=acts(y+2,[('Open script','o'),('Show on timeline','o'),('Stop','off')])
    para(1100,y+2,'Stop, pause and restart stay in Claude Code, under /workflows. Constellate did not start this session.',320,11.5,T3,17)
    end('now-6-workflow')
def hm(t): return f'14:{int(t):02d}'
def timeline_workflow():
    ag=sim(); A=[g for g in ag if g['ph']==1]
    begin(); head('Timeline  ·  session','Claude Code  ·  session 2','2 turns  ·  1 workflow run  ·  25 agents so far')
    x0,x1,t0,t1=110,1040,9,27; X=lambda t: x0+(t-t0)/(t1-t0)*(x1-x0); yl=236
    for t in range(9,28,3): line(X(t),176,X(t),716,LN,1,'2 5'); mono(X(t),168,hm(t),11,T3,'middle')
    line(x0,yl,x1,yl,LN)
    for i,(s,e) in enumerate([(9.2,11.5),(12.0,NOW)]): rect(X(s),yl-20,X(e)-X(s),40,ORANGE,ORANGE,1.5,6,fo=0.2); tx(X(s)+10,yl-28,f'Turn {i+1}',11.5,T2)
    for (t,lab,c) in [(9.2,'opus[1m]  ·  high',T3),(11.9,'effort high to xhigh',T2)]: line(X(t),yl-20,X(t),yl-50,c,1); circ(X(t),yl-50,2.5,c); mono(X(t)+8,yl-46,lab,10.5,c)
    path(f'M {X(RUN0):.1f} {yl+22} V {yl+38} H {X(NOW):.1f}',ORANGE,1.5)
    tx(X(RUN0)+12,yl+62,'Run  ·  audit-routes',13,T,600); tx(X(RUN0)+24+tw('Run  ·  audit-routes',13,600),yl+62,'allowed in its terminal at 14:12  ·  the plan is held by a script',11.5,T3)
    y1=yl+100; cap(X(RUN0)+12,y1,'Phase 1  ·  Find routes'); rect(X(RUN0),y1+10,X(13.3)-X(RUN0),4.5,ORANGE,rx=2.2,op=0.6)
    y2=y1+46; cap(X(13.5)+2,y2,'Phase 2  ·  Audit  ·  24 agents, 16 at once'); by=y2+12
    for i,g in enumerate(A):
        yy=by+8*i; xs=X(g['s']); xe=X(min(g['e'],NOW))
        if g['st']=='done': rect(xs,yy,xe-xs,4.5,ORANGE,rx=2.2,op=0.6)
        elif g['st']=='work': rect(xs,yy,xe-xs,4.5,ORANGE,rx=2.2); circ(xe,yy+2.2,3.2,G,ORANGE,1.6)
        else: rect(xs,yy,xe-xs,4.5,G,CRIT,1.25,2.2); line(xe+6,yy-1.5,xe+13,yy+5.5,CRIT,1.5); line(xe+13,yy-1.5,xe+6,yy+5.5,CRIT,1.5); mono(xe+20,yy+6,'a-08 failed',10.5,T3)
        if g['id'] in (5,12): line(xe+6,yy+2.2,X(NOW)+12,yy+2.2,E,1,'2 4'); star(X(NOW)+22,yy+2.2,6.5,stroke=T2,sw=1.25,fill=G); circ(X(NOW)+28,yy-4,3.6,ORANGE); mono(X(NOW)+38,yy+6,('F-31' if g['id']==5 else 'F-32')+f"  from a-{g['id']:02d}",10.5,T2)
    y3=by+8*24+28; cap(X(NOW)+16,y3,'Phase 3  ·  Verify'); rect(X(NOW)+16,y3+10,X(26.4)-X(NOW)-16,30,'none',LS,1,6,'4 4'); tx(X(NOW)+30,y3+30,'not started  ·  one agent per finding',11.5,T3)
    line(X(NOW),176,X(NOW),716,T,1.25); tx(X(NOW)+7,198,'now',11,T,600)
    lx=x0; ly=764
    for (kind,lab) in [('done','finished'),('work','working'),('fail','failed')]:
        if kind=='done': rect(lx,ly-6,26,4.5,ORANGE,rx=2.2,op=0.6)
        elif kind=='work': rect(lx,ly-6,26,4.5,ORANGE,rx=2.2); circ(lx+26,ly-3.8,3.2,G,ORANGE,1.6)
        else: rect(lx,ly-6,26,4.5,G,CRIT,1.25,2.2)
        tx(lx+38,ly,lab,11.5,T3); lx+=58+tw(lab,11.5)
    star(lx+6,ly-4,6.5,stroke=T2,sw=1.25,fill=G); tx(lx+20,ly,'a finding, with the agent that made it',11.5,T3)
    tx(x0,ly+24,'One bar is one agent. The settings a session ran with are marked on its lane when they change.',12,T3)
    frame(['Everything','shop','route audit','Claude Code 2'],2,1,st=ST,clock='14:21:24',comp=COMP)
    y=thread([('sep','Claude Code  ·  session 2  ·  turn 2 of 2'),('tool','settings: effort high to xhigh'),('you','','14:12','ultracode: audit every route handler under src/routes/ for missing auth checks'),('tool','Workflow audit-routes: allowed'),('sep',''),
              ('agent','CC','14:12','I wrote a workflow for this. It finds the route files, audits each one with its own agent, then verifies every finding before it reports.'),('tool','phase 1  Find routes: 24 files'),('tool','phase 2  Audit: 14 of 24 finished, 1 failed'),('tool','found F-31 and F-32, not yet verified')])
    para(1100,y+10,'You typed this in its terminal. Constellate keeps the first line of each turn and what the hooks report.',320,11.5,T3,17)
    end('timeline-4-workflow')
NAMES=['none','minimal','low','medium','high','xhigh','max']
def ladder(x,y,w,cur,sup):
    step=w/6; line(x,y,x+w,y,LN,1.5)
    for i,n in enumerate(NAMES):
        cx=x+i*step
        if n==cur: circ(cx,y,5.5,T)
        elif n in sup: circ(cx,y,4,P,LS,1.25)
        else: circ(cx,y,1.6,E)
        tx(cx,y+21,n,10,T if n==cur else (T3 if n in sup else E),600 if n==cur else 400,'start' if i==0 else ('end' if i==6 else 'middle'))
def stops(x,y,w,cur,native,avail):
    sw_=w/4; rect(x,y,w,28,'none',LN,1,6)
    for i,n in enumerate(['Plan','Ask','Edit','Auto']):
        if n==cur: rect(x+i*sw_+2,y+2,sw_-4,24,PR,'none',0,5)
        tx(x+i*sw_+sw_/2,y+18.5,n,12,T if n==cur else (T2 if n in avail else E),600 if n==cur else 400,'middle')
    mono(x,y+46,native,11,T3)
def gauge(x,y,w,used,win,label):
    if win: rect(x,y,w,6,LN,rx=3); rect(x,y,max(6,w*used/win),6,T2,rx=3); mono(x,y+23,label,11.5,T2)
    else: rect(x,y,w,6,'none',LS,1,3,'3 3'); tx(x,y+23,label,11.5,T3)
def sheet(x,m,title,way,model,ctx,eff,sup,mode,native,avail,how,only,rows,foot):
    w=300; rect(x-18,104,w+36,512,P,LN,1,8)
    disc(x+9,132,m); tx(x+26,136.5,title,13.5,T,600); tx(x+w,136.5,way,11.5,T3,400,'end'); line(x-18,154,x+w+18,154,LN)
    y=182; cap(x,y,'Model'); cap(x+w,y,how[0],anchor='end'); mono(x,y+23,model,13,T)
    y=236; cap(x,y,'Context'); gauge(x,y+13,w,*ctx)
    y=300; cap(x,y,'Effort'); cap(x+w,y,how[1],anchor='end'); ladder(x,y+20,w,eff,sup)
    y=372; cap(x,y,'Mode'); cap(x+w,y,how[2],anchor='end'); stops(x,y+11,w,mode,native,avail)
    line(x-18,446,x+w+18,446,LN); y=472; cap(x,y,only)
    for i,(l,v) in enumerate(rows): tx(x,y+25+24*i,l,12.5,T); mono(x+w,y+25+24*i,v,11.5,T2,'end')
    para(x,y+25+24*len(rows)+4,foot,w,11.5,T3,17)
def settings_sheet():
    h=676; begin(h); tx(40,46,'One sheet, three harnesses',20,T,600); tx(40,72,'Model, context, effort and mode read the same on every session. What only one harness has stays under its own name.',13,T2)
    sheet(58,'CP','Copilot  ·  session 3','driving  ·  SDK','gpt-5.4',(86,400,'86k of 400k tokens'),'medium',{'low','medium','high','xhigh'},'Ask','interactive',{'Plan','Ask','Auto'},('live','live','live'),'Only in GitHub Copilot',
          [('Autopilot','off'),('Fleet','not running'),('Sub-agents','on  ·  2 custom')],'Changes apply now. A new effort takes hold at the next model request.')
    sheet(406,'CC','Claude Code  ·  session 2','beside  ·  hooks','opus[1m]',(0,0,'Use not reported  ·  window 1M, from the tag'),'xhigh',{'low','medium','high','xhigh','max'},'Ask','default',{'Plan','Ask','Edit','Auto'},('read','read','read'),'Only in Claude Code',
          [('Ultracode','not reported'),('Workflows started','1 in this session'),('Workflow size','medium  ·  default')],'Started in a terminal, so the sheet only reads. To change effort, type /effort high there.')
    sheet(754,'CX','Codex  ·  session 1','driving  ·  app-server','gpt-5.4',(118,272,'118k of 272k tokens'),'high',{'minimal','low','medium','high','xhigh'},'Ask','on-request  ·  workspace-write',{'Plan','Ask','Edit','Auto'},('live','next turn','read'),'Only in Codex',
          [('Goal','active  ·  41% of budget'),('Sub-agents','on  ·  6 at once'),('Also offers effort','ultra, persistent')],'Changes reach the thread now, or the next turn. The stop is read from two Codex settings.')
    x=1106; rect(1088,104,312,512,R,LS,1,8); cap(x,132,'Model  ·  Copilot session 3'); rect(x,146,276,28,P,LN,1,6); tx(x+12,164.5,'Filter',12.5,T3)
    y=204; cap(x,y,'GitHub Copilot  ·  this session'); y+=14
    for i,(n,c,e) in enumerate([('gpt-5.4','400k','low to xhigh'),('claude-sonnet-5','200k','low to max'),('gpt-5.2-codex','272k','low to xhigh'),('Auto','by tier','Copilot picks the model')]):
        if i==0: rect(x-8,y,292,42,PR,'none',0,6); circ(x+268,y+21,3.5,T)
        mono(x,y+18,n,12.5,T); tx(x,y+34,e,11,T3); mono(x+(252 if i==0 else 276),y+18,c,11.5,T2,'end'); y+=46
    y+=14; line(1088,y,1400,y,LN); y+=26; cap(x,y,'Other harnesses  ·  a new session'); y+=14
    for (m,n,c) in [('CC','opus[1m]','1M'),('CX','gpt-5.5','not reported')]: disc(x+9,y+14,m,op=0.75); mono(x+26,y+18,n,12.5,T2); mono(x+276,y+18,c,11.5,T3,'end'); y+=34
    para(x,y+16,'Window sizes come from each harness. A session keeps its harness: pick a model below and Constellate offers a hand-off.',276,11.5,T3,17)
    tx(40,h-24,'Names and numbers are examples. The app shows what each harness reports, and says so when it reports nothing.',11.5,T3)
    end('settings-1-sheet')
for f in (now_workflow,timeline_workflow,settings_sheet): f()
print('d done')
