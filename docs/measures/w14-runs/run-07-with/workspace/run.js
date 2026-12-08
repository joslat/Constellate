// Turns a RelateDb into run(query, params) -> rows.
export function makeRun(db) {
  return (query, params) => {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;
  };
}
