# Tenant Clustering Internals

This topic describes how the tenant clustering feature is wired into Orchard Core and which services it adds.

## Overview

Tenant clustering combines Orchard Core tenant resolution with YARP proxy routing:

1. the current node resolves the tenant from the incoming request
2. Orchard Core computes a stable cluster slot for that tenant
3. the request is associated with a target cluster
4. YARP forwards the request to that cluster
5. backend nodes execute the tenant pipeline and can release it after inactivity

The cluster is the placement boundary. A tenant maps to one cluster at a time, not to every cluster.

## Main components

| Component | Responsibility |
| --- | --- |
| `ShellSettingsExtensions.GetClusterSlot()` | Computes a stable slot from the tenant identifier using CRC16/XMODEM. |
| `ShellSettingsExtensions.GetClusterId()` | Maps a tenant slot to a configured cluster ID. |
| `HttpContextExtensions.AsClustersProxy()` | Detects whether the current request should be forwarded by the clustering proxy. |
| `ClusterFeature` | Carries the selected cluster ID through the request pipeline. |
| `ClustersOptionsSetup` | Binds and validates the `OrchardCore:Clusters` configuration into `ClustersOptions`. |
| `ClustersProxyConfigFilter` | Updates the YARP route template to keep the original `Host` header and to let the tenants decide their request size limits. Rejects an invalid `OrchardCore:Clusters` configuration, so that YARP and `ClustersOptions` both keep their last valid values. |
| `AddTenantClusters()` | Also adds a YARP request transform setting the loop-prevention request header to the current `ProxySecret`. |
| `ClustersProxyMatcherPolicy` | Only selects the YARP route template for the requests that the current node should forward. |
| `ClustersProxyMiddleware` | Reassigns a YARP proxy request to the selected cluster. |
| `ClustersRoutingMiddleware` | Runs before `UseOrchardCore()`. Resolves the tenant, sets `ClusterFeature` and runs the YARP route, or removes the secret and lets the request run the tenant. |
| `ModularTenantRouterMiddleware` | Records the last request timestamp for tenant pipelines. |
| `ClusteredTenantInactivityService` | Releases idle tenant shell contexts based on `MaxIdleTime`. |

## Request flow

### 1. Edge request

On a node acting as the clustering proxy, `ClustersRoutingMiddleware` resolves the tenant first. When clustering applies, it computes the destination cluster ID, stores it in `ClusterFeature` and runs the YARP route selected by the routing, so the request doesn't enter the Orchard Core pipeline.

A request matching a more specific endpoint isn't forwarded to the cluster of its tenant. Another YARP route runs right away with its own cluster, also without building the tenant. Any other endpoint mapped by the host application, such as a `MapGet()`, runs in the pipeline of the tenant as it does without clustering.

### 2. Proxy routing

`UseTenantClusters()` runs first in the YARP pipeline. `ClustersProxyMiddleware` reads `ClusterFeature.ClusterId` and reassigns the request to the matching configured YARP cluster.

### 3. Loop prevention

A YARP request transform sets the `From-Clusters-Proxy` header of the forwarded requests to the `ProxySecret`, replacing any value sent by the client. A node with `Enabled` set to `true` only skips redistribution when this header has its own `ProxySecret`, then removes it before executing the tenant. The same condition is evaluated on each request by `ClustersProxyMatcherPolicy` and `ClustersRoutingMiddleware`, so the host level route is never selected for a request running the tenant pipeline, including after a configuration reload.

### 4. Backend tenant execution

On backend nodes, `ModularTenantRouterMiddleware` updates `ShellContext.LastRequestTimeUtc` before invoking the tenant pipeline. This keeps inactivity tracking aligned with real request traffic.

## Inactivity handling

`ClusteredTenantInactivityService` is a hosted service registered by `AddTenantClusters()`. It runs each minute and, for each tenant of the node:

1. checks whether a tenant pipeline has already been built
2. reads `ShellContext.LastRequestTimeUtc`
3. compares it with the configured `MaxIdleTime`
4. releases the shell context when the timeout has expired, unless it is still in use by a request or a background task

Releasing the shell context removes the cached tenant pipeline and service scope. Orchard Core rebuilds them on the next request.

## Placement and availability model

Tenant clustering is primarily a sharding mechanism for tenant execution:

- `ShellSettingsExtensions.GetClusterSlot()` gives each tenant a stable placement key
- `ShellSettingsExtensions.GetClusterId()` chooses exactly one configured cluster for that key
- the proxy forwards the request to that cluster and backend execution happens there

This is different from running every tenant on every node.

If you need availability for a tenant, provide multiple YARP destinations inside the same cluster and make sure those destinations all have access to the same tenant configuration and data. In that model, YARP provides load balancing and passive failover within the tenant's assigned cluster.

## Reassignment behavior

When slot ranges change because you add or remove a cluster, affected tenants are reassigned by configuration. The move is lazy:

1. the next request is forwarded to the newly selected cluster
2. Orchard Core builds the tenant shell on that backend on demand
3. the previous backend instance remains until it is released, for example by `ClusteredTenantInactivityService`

There is no proactive tenant migration, no state copy performed by this feature, and no built-in warmup of the new backend pipeline.

When `OrchardCore:Clusters` is backed by a configuration provider that supports reload notifications, the running clustering proxy observes those changes dynamically. In that case, adding or removing clusters changes tenant placement on the next request without restarting the proxy node.

## Configuration assumptions

- clustering is configured through `OrchardCore:Clusters`
- tenant slot ranges are inclusive
- `MaxIdleTime` applies to the tenants running on the node reading it
- the route identified by `ClustersOptions.RouteTemplate` is the catch-all route used for clustered forwarding

## Operational notes

- keep `UseTenantClusters()` first in the proxy pipeline so the cluster assignment happens before session affinity or load balancing
- choose non-overlapping `SlotRange` values
- use a shared clustering configuration across proxy and backend nodes, including `MaxIdleTime` that is read by the backend nodes
- share the tenant list across all the nodes, as the proxy places a tenant from its own list, see [Creating or changing a tenant](../../reference/modules/ReverseProxy/TenantClusters.md#creating-or-changing-a-tenant)
- keep `Enabled` set only on nodes that should actively redistribute tenant requests, and use the same `ProxySecret` on all of them
- make sure every backend destination that may receive a tenant request can serve that tenant data
- use a configuration provider for `OrchardCore:Clusters` that supports reload notifications if you want placement changes to apply dynamically

## Failure behavior

Without a configuration change, the feature does not automatically move a tenant to a different cluster.

- If a destination inside the selected cluster fails and other destinations remain healthy in that same cluster, YARP can continue routing there once its health checks have been configured and detect the failure.
- If the whole selected cluster becomes unavailable, requests for tenants assigned to that cluster fail until the cluster is restored or the clustering configuration is changed.

## Related documentation

- [Tenant Clustering](../../reference/modules/ReverseProxy/TenantClusters.md)
- [Local Tenant Clustering Demo](local-demo.md)
- [Reverse Proxy](../../reference/modules/ReverseProxy/README.md)
- [Tenants](../../reference/modules/Tenants/README.md)
