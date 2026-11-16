import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
def card(x,title,to,text,ph,deliver,route,note=''):
    y=96; rect(x,y,264,330,P,LN,1,6); cap(x+16,y+28,title); lab=to[1]; cw=tw(lab,12,500)+38; rect(x+16,y+44,cw,24,PR,'none',0,5); toicon(to[0],x+30,y+56); tx(x+44,y+60,lab,12,T,500)
    if note: tx(x+248,y+60,note,11.5,T3,400,'end')
    typed=bool(text); lines=wrap(text or ph,150,13)[:4]; rect(x+16,y+78,232,96,R,T if typed else LS,2 if typed else 1,6)
    for i,ln in enumerate(lines): tx(x+28,y+101+20*i,ln,13,T if typed else T3)
    rect(x+180,y+140,28,28,'none',LS,1,6); rect(x+190,y+146,8,11,'none',T2,1.4,4); path(f'M {x+187} {y+155} a 7 7 0 0 0 14 0',T2,1.4); line(x+194,y+162,x+194,y+164,T2,1.4)
    rect(x+214,y+140,28,28,T,'none',0,6); path(f'M {x+228} {y+160} V {y+149} M {x+223} {y+154} L {x+228} {y+149} L {x+233} {y+154}',G,2)
    yy=para(x+16,y+196,deliver,232,12,T,17,600); cap(x+16,yy+18,'Route'); para(x+16,yy+38,route,232,12,T2,17)
def composer_states():
    begin(450); tx(40,44,'One composer, five addressees',20,T,600); tx(40,68,'The selection sets who you talk to. The line under the input says when the message arrives, before you send it.',13,T2)
    card(40,'Nothing selected',('mind','The mind'),'','Ask a question, or type MATCH','Answers now, as a path on the canvas','In process. The query is shown and can be edited.')
    card(316,'An agent that waits',('CP','Copilot  ·  session 3'),'Use D-12, and keep the cap at five.','','Answers its question now, in place','Returned through the agent-stop hook, because the session is held.','held')
    card(592,'An agent that works',('CC','Claude Code  ·  1'),'Keep the public method names.','','Arrives at its next stop','The stop hook. Steering now is offered only for sessions Constellate started.')
    card(868,'A task',('task','checkout retry  ·  2'),'Refunds retry at most three times.','','Each session receives it at its next stop','Marked as a decision, it is also written to the mind.')
    card(1144,'The overseer',('over','The overseer'),'Keep Copilot going until the tests pass. Ask me before any migration.','','Becomes a standing instruction','Kept in the mind and listed in Memory.')
    end('talk-composer-states')
def kit():
    begin(900); tx(40,48,'Night chart: the kit',20,T,600); tx(40,72,'Every colour, face and part the frame uses. Hue and state colours belong to content only.',13,T2)
    cap(40,112,'Surfaces and lines'); x=40
    for (n,hx,c) in [('ground',G,''),('panel',P,'1.08'),('raised',R,'1.20'),('pressed',PR,'1.38'),('line',LN,'1.4'),('line-strong',LS,'4.6')]:
        rect(x,124,100,48,hx,LN,1,6); tx(x,190,n,12,T); mono(x,206,hx,10.5,T3); x+=112
    cap(40,244,'Text'); y=270
    for (n,c,r) in [('Primary text',T,'15.7 to 1'),('Secondary text',T2,'10.1 to 1'),('Labels, placeholders, disabled',T3,'6.3 to 1')]: tx(40,y,n,14,c,500); mono(300,y,c,11,T3); tx(390,y,r,12,T2); y+=26
    cap(40,372,'Agent hues: marks only'); x=40
    for (n,hx,r) in [('blue','#3987e5','5.0'),('orange','#d95926','4.7'),('aqua','#199e70','5.3'),('yellow','#c98500','5.9'),('magenta','#d55181','4.6'),('green','#008300','3.7'),('violet','#9085e9','5.8'),('red','#e66767','5.6')]:
        poly(hexpts(x+16,404,15),G,hx,2.5); tx(x+40,402,n,12,T); mono(x+40,417,r,10.5,T3); x+=90
    cap(40,462,'State colours: marks only'); x=40
    for (n,hx,r) in [('good','#0ca30c','5.4'),('warning','#fab219','9.8'),('serious','#ec835a','6.8'),('critical','#d03b3b','3.8')]: circ(x+12,492,10,'none',hx,3); tx(x+32,490,n,12,T); mono(x+32,505,r,10.5,T3); x+=120
    cap(40,552,'Kinds: the icon set is the legend'); x=40
    for (k,n,s) in [('file','Circle','a thing: file, symbol'),('evt','Square','an event: tool call, change'),('dec','Diamond','a judgment: decision, claim')]: nd(k,x+12,582,stroke=T2); tx(x+34,580,n,12.5,T,600); tx(x+34,596,s,11,T3); x+=220
    x=40
    for (k,n,s) in [('agent','Hexagon','an actor: agent, overseer'),('fact','Star','knowledge: fact'),('task','Capsule','an intent: task')]:
        if k=='agent': poly(hexpts(x+12,632,10),G,T2,1.5)
        elif k=='task': rect(x,626,24,12,G,T2,1.5,6)
        else: nd(k,x+12,632,stroke=T2)
        tx(x+34,630,n,12.5,T,600); tx(x+34,646,s,11,T3); x+=220
    cap(40,700,'Attention states'); x=40
    for (st,n) in [('work','working'),('rest','resting'),('wait','waiting on you'),('stall','stalled'),('pause','paused'),('fail','failed')]: agent(x+34,756,'CP',st,r=14,name=False); tx(x+34,812,n,11.5,T2,400,'middle'); x+=112
    X0=760; cap(X0,112,'Type'); y=140
    for (s,size,w_,spec,fam) in [('View title',20,600,'Inter 20 / 28, weight 600','Inter'),('Panel title',15,600,'Inter 15 / 22, weight 600','Inter'),('Body and controls',13,400,'Inter 13 / 20','Inter'),('Secondary',12,400,'Inter 12 / 18','Inter'),('LABEL',10.5,500,'Inter 11 / 16, tracked','Inter'),('MATCH (d:Decision)',12.5,400,'JetBrains Mono 12.5 / 20','JetBrains Mono')]:
        tx(X0,y,s,size,T,w_,fam=fam,ls=0.5 if s=='LABEL' else 0); tx(X0+300,y,spec,12,T3); y+=34
    cap(X0,372,'Buttons'); x=btn(X0,384,'Correct','p'); x=btn(x,384,'Pin','o'); x=btn(x,384,'Retract','x'); x=btn(x,384,"Use the overseer's draft",'d'); btn(x,384,'Correct','off')
    tx(X0,434,'Primary is paper white. Removing acts carry the critical glyph. The overseer is dashed. Replay turns acts off.',11.5,T3)
    cap(X0,474,'Tabs and harness chips'); x=X0
    for i,t in enumerate(('Inspector','Conversation','Memory')):
        w_=tw(t,13,600 if i==0 else 400); tx(x,502,t,13,T if i==0 else T2,600 if i==0 else 400)
        if i==0: rect(x,512,w_,2,T)
        x+=w_+26
    x=X0+300
    for (m,st) in [('CP','wait'),('CC','work'),('CX','rest')]: disc(x+9,497,m); tx(x+24,501.5,NAME[m],12.5,T); w_=tw(NAME[m],12.5); sg(x+24+w_+12,497,st,HUE[m]); x+=24+w_+36
    cap(X0,556,'Attention card'); rect(X0,568,430,28,R,LS,1,6); sg(X0+18,582,'wait'); disc(X0+42,582,'CP'); tx(X0+60,586.5,'Which retry policy should PaymentClient use?',12.5,T); tx(X0+418,586.5,'0:42',11.5,T3,400,'end')
    cap(X0,636,'Memory row'); rect(X0-8,648,640,36,PR,'none',0,6); rect(X0-8,652,2.5,28,T); diamond(X0+12,666,7,stroke=T2,sw=1.25,fill='none'); mono(X0+34,670,'D-12',11.5,T3); tx(X0+84,670.5,'Retry payments with backoff',13,T,600); disc(X0+330,666,'CC'); tx(X0+347,670,'Claude Code',12,T2); circ(X0+446,666,4,'none',T2,1.25); tx(X0+458,670,'declared',12,T2); tx(X0+624,670,'14:02',11.5,T3,400,'end')
    cap(X0,724,'Yours and the overseer’s'); rect(X0,738,2,44,T); tx(X0+14,752,'You',12,T,600); tx(X0+14,772,'A solid paper-white bar, ring or fill is yours.',12.5,T2)
    line(X0+321,738,X0+321,782,T,1.75,'4 3'); tx(X0+334,752,'Overseer',12,T,600); tx(X0+334,772,'Dashed paper white is the overseer.',12.5,T2)
    cap(X0,822,'Measure'); tx(X0,846,'4 px grid  ·  controls 32 px, 44 px under touch  ·  radius 6 px  ·  hairlines 1 px  ·  focus ring 2 px with a 2 px gap',12,T2)
    end('style-night-chart-kit')
composer_states(); kit(); print('c done')
