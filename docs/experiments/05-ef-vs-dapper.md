# Lab 05 experiment — EF read context versus Dapper

The selected baseline is `lab/05-cross-schema-reads`: an internal EF Core read context executes a count and a paged projection. `experiment/05-dapper-cross-schema-reads` changes only `IListEnrollmentDetailsReader` to Dapper 2.1.79 and one parameterized PostgreSQL statement.

Both branches retain the same HTTP endpoint, flat Contracts DTO, Application validation, owner migration and index, architecture rules, and integration tests. EF continues to implement all write paths in the experiment; Dapper does not replace the module's persistence strategy.

Dapper removes duplicated EF read models but leaves explicit SQL coupled to three physical schemas. EF avoids handwritten SQL but duplicates minimal mapping and risks becoming an accidental global context. The experiment records these trade-offs; it is not the baseline selected for `main` and it does not claim a universal performance winner. PostgreSQL views and a third manual Npgsql alternative are deliberately excluded.
