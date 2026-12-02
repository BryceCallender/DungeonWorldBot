// Each dashboard is given its settings through environment variables as it starts (see DashboardHost), so they start,
// and their tests run, one at a time
[assembly: CollectionBehavior(DisableTestParallelization = true)]
