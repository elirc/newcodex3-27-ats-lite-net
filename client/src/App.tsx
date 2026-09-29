const stages = [
  { name: "Applied", candidates: ["Noah Patel"] },
  { name: "Screen", candidates: ["Maya Chen"] },
  { name: "Interview", candidates: ["Iris Wong"] },
  { name: "Offer", candidates: [] }
];

export default function App() {
  return (
    <main>
      <header>
        <h1>ATS Lite</h1>
        <p>Pipeline stages, resume scan status, interview conflicts, and structured feedback.</p>
      </header>

      <section className="board">
        {stages.map((stage) => (
          <article key={stage.name}>
            <h2>{stage.name}</h2>
            {stage.candidates.length === 0 ? <p>No candidates</p> : stage.candidates.map((candidate) => (
              <div className="card" key={candidate}>
                <strong>{candidate}</strong>
                <span>Resume clean | Technical interview scheduled</span>
              </div>
            ))}
          </article>
        ))}
      </section>

      <aside>
        <strong>Conflict check</strong>
        <p>Interviewer calendar overlap query blocks 3:00-4:00 PM because an interview already exists.</p>
      </aside>
    </main>
  );
}
