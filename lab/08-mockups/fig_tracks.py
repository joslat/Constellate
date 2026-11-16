import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
# The build as eight tracks over four weeks. Day 0 is Monday 16 November 2026.
H=676; begin(H)
tx(40,46,'The build: eight tracks, four gates',20,T,600); tx(40,72,'A filled bar is on the path to the loop. An outlined bar is an addition that can be cut. The dashed bar is a spike with a yes or no at its end.',13,T2)
x0,dw=250,43.5; X=lambda d: x0+d*dw; top=132; rh=50
days=['Mon','Tue','Wed','Thu','Fri','Sat','Sun']
for d in range(0,26):
    wd=d%7
    if wd>=5: rect(X(d),top-6,dw,rh*9+16,P,'none',0,0,fo=0.6)
for w,(lab) in enumerate(['16 to 20 November','23 to 27 November','30 November to 4 December','7 to 10 December']):
    cap(X(w*7)+2,top-34,f'Week {w+1}'); tx(X(w*7)+2+tw(f'WEEK {w+1}',10.5,500)+12,top-34,lab,11.5,T3)
for d in range(0,26):
    if d%7<5: mono(X(d)+dw/2,top-14,str((16+d) if d<15 else (d-14)),10,T3,'middle')
rows=[('Contracts','yours to write and to change'),('A  Store','Relate over Bolt, the ledger'),('B  Mind host','tools, packets, approval'),('C  Recorder','Agent Host, then hooks'),('D  App','frame and four views'),('E  Fixture and checks','importer, tests, AgentEval'),('F  Budget and hand-over','gauge, hearts, the sheet'),('G  Memory layer','AgentMemory on the same store'),('H  Demo and submission','replay, builds, video')]
for i,(a_,b_) in enumerate(rows):
    y=top+i*rh+rh/2; tx(40,y,a_,13,T,600); tx(40,y+16,b_,11,T3); line(40,top+(i+1)*rh,X(26),top+(i+1)*rh,LN,1)
line(40,top,X(26),top,LN,1)
def bar(i,d0,d1,label,kind='must'):
    y=top+i*rh+7; x=X(d0)+3; w_=X(d1+1)-X(d0)-6
    if kind=='must': rect(x,y,w_,rh-14,T2,T2,1.25,6,fo=0.26)
    elif kind=='spike': rect(x,y,w_,rh-14,'none',WARN,1.5,6,'5 4')
    else: rect(x,y,w_,rh-14,'none',LS,1.25,6)
    lines=wrap(label,w_-14,11); lines=lines[:2]
    for k,ln in enumerate(lines): tx(x+8,y+(rh-14)/2+4+(k-(len(lines)-1)/2)*14,ln,11,T if kind=='must' else T2)
bar(0,0,1,'the five contracts')
bar(1,1,4,'serve, schema, six operations, three queries'); bar(1,7,9,'.mind/ at approval, replay loader'); bar(1,14,15,'worktrees','add')
bar(2,1,4,'tools on a memory store, then the real one'); bar(2,7,11,'real chats, the gate, approval in the composer')
bar(3,0,3,'Agent Host spike','spike'); bar(3,7,11,'live sessions on GitHub Copilot'); bar(3,14,18,'sub-agents, then Claude Code','add')
bar(4,1,4,'frame, Workspace now, on recorded events'); bar(4,7,11,'Timeline, Memory, Inspector, composer'); bar(4,14,18,'tray, bands, budget, Presence','add')
bar(5,1,3,'importer, recovery tests'); bar(5,7,9,'behaviour checks')
bar(6,9,11,'Copilot gauge'); bar(6,14,18,'hearts, hand-over','add')
bar(7,15,17,'ask the mind','add')
bar(8,11,11,'rec.'); bar(8,18,18,'rec.'); bar(8,21,24,'builds, replay, video, submit')
for (d,lab,sub) in [(4,'Gate 1','the loop from recorded events'),(11,'Gate 2','the loop live, or the fallback'),(18,'Freeze','nothing new after this'),(24,'Submit','a day before the deadline')]:
    xx=X(d+1)-2; line(xx,top-4,xx,top+rh*9+8,T,1.5); yb=top+rh*9+26
    tx(xx,yb,lab,12.5,T,600,'end'); tx(xx,yb+16,sub,11,T3,400,'end'); mono(xx,yb+32,['Fri 20 Nov','Fri 27 Nov','Fri 4 Dec','Thu 10 Dec'][[4,11,18,24].index(d)],10.5,T2,'end')
end('build-tracks')
