async function getApiHealth() {
  const res = await fetch("http://localhost:5044/health");
  return res.json();
}

export default async function Home() {
  const health = await getApiHealth();

  return (
    <main className="p-6">
      <h1 className="text-xl font-semibold">
        AI ETL Knowledge System
      </h1>
      <p className="text-sm text-gray-500 mt-2">
        Ingest documents and query them using AI.
      </p>
      <p className="text-sm mt-4">API status: {health.status}</p>
    </main>
  );
}
