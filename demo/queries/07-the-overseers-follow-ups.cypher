// The Overseer's follow-ups: which session it kept going, in what order, under which of your permissions, and how the
// turn it started ended. "Once" is a single Send you pressed; "Keep going" is the permission you gave one session;
// "workspace permission" is the standing permission you gave in Settings, under which it sends with no click.
MATCH (s:Session)-[:HAS_COMMAND]->(c:SessionCommand {action: 'follow-up'})
OPTIONAL MATCH (earlier:Session) WHERE earlier.role = s.role AND earlier.started <= s.started
WITH s, c, count(DISTINCT earlier) AS n
RETURN CASE WHEN s.role = 'Coding' THEN 'Coding ' + toString(n) ELSE coalesce(s.role, s.id) END AS session,
       c.sequence AS followUp,
       CASE WHEN c.overseerGrant IS NOT NULL THEN 'by itself, under your workspace permission'
            WHEN c.overseerStanding THEN 'by itself, under Keep going'
            ELSE 'once, when you pressed Send' END AS sent,
       c.result AS result
ORDER BY session, followUp