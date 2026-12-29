# Deploying to Kubernetes

The Helm chart in `deploy/helm/tidewatch` uses only standard Kubernetes objects, so it suits AKS, EKS or any other cluster. It has been linted and rendered, but not yet installed on a real cluster.

You need a cluster, a container registry, PostgreSQL with five databases, and RabbitMQ.

1. Build and push the images from the repository root. Use the same tag for all seven.

   ```bash
   docker build -f deploy/gateway.Dockerfile -t $REGISTRY/tidewatch-gateway:0.1.0 .
   for s in Discovery Themes Trust Radar Flow Assistant; do
     docker build -f deploy/service.Dockerfile --build-arg PROJECT=TideWatch.$s -t $REGISTRY/tidewatch-${s,,}:0.1.0 .
   done
   ```

2. Create the Secret `tidewatch-connections` with the keys `rabbitmq`, `discovery`, `themes`, `trust`, `radar` and `flow`. In production, fill it from Azure Key Vault or AWS Secrets Manager.
3. Create the Secret `tidewatch-gmgn` with your GMGN key under `apiKey`, from the same vault. Without it, everything except smart money, coins and traders works.
4. Install: `helm install tidewatch deploy/helm/tidewatch --set image.registry=$REGISTRY`
5. Open it: `kubectl port-forward service/tidewatch-gateway 5100:80`, then http://localhost:5100

**Before you expose it:** TideWatch has no login, so the ingress is off by default. Put authentication in front first. DEX Screener's terms also don't allow passing its data on to others, and we haven't been able to read GMGN's terms, so ask them before anyone else can see it.

Terraform for the cluster, registry, database and queue comes once you've picked a cloud, because almost none of it is shared between Azure and AWS.
