# 1. In-memory data and direct sockets first

**Decision.** Services start with an in-memory database and exchange events over local sockets. Configuration switches them to PostgreSQL and RabbitMQ.

**Why.** Containers can't run on the development PC until virtualization is turned on. Nothing should wait for that.

**Price.** History is lost whenever the services stop, so rewind and the report card start over. A crash can lose events, so services re-announce their state every few minutes. In PostgreSQL mode, data and outgoing events commit together (the outbox pattern).
