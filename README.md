# **XywinCollectorCore**
This is a .NET V4-based multi-threading framework that will fire off queries to multiple targets on a schedule.  The query 
results are collected into DataTables and then persisted in a central repository database.

The architecture uses base classes to implement the core functionality.  This allows information to be acquired from multiple source mechanisms and to host the persisted repository data in a "generic" database.  Specific source information access code and repository database manipulation will implemented in derived classes.  Data is collected as messages and is internally directed for processing via queues.

The data controller and queries are configured via XML files.  

The latest version has reworked the multi-threaded work queues.  Individual work queues can be created and assigned to a
specific data provider or even a set of queries.  This is to allow a mixture of slow and fast queries to be separately 
queued and scheduled for better co-existence.

The Target base class is how an external resource is access and information retrieved. is inherited by information specific Target classes.  The derived classes used to access specific information sources are:
1) TargetSql - (Microsoft SQL Server)
2) TargetWMI - (Microsoft Windows Instrumentation Interface - WMI)