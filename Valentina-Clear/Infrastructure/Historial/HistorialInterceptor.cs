using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Valentina_Clear.Infrastructure.Data;

namespace Valentina_Clear.Infrastructure.Historial
{
    /// <summary>
    /// F-03: escribe los registros pendientes del historial justo antes de confirmar la transacción,
    /// dentro de ella. Si la transacción se deshace, los pendientes se descartan.
    /// </summary>
    public sealed class HistorialInterceptor : DbTransactionInterceptor
    {
        public static readonly HistorialInterceptor Instancia = new();

        private HistorialInterceptor() { }

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context is AppDbContext db)
                await db.EscribirHistorialAsync(cancellationToken);
            return result;
        }

        public override InterceptionResult TransactionCommitting(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
        {
            // El historial se escribe con consultas asincrónicas: una transacción con cambios se confirma con CommitAsync.
            if (eventData.Context is AppDbContext db && db.HayHistorialPendiente)
                throw new InvalidOperationException("Hay cambios para el historial: confirmá la transacción con CommitAsync.");
            return result;
        }

        public override ValueTask<DbTransaction> TransactionStartedAsync(
            DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
        {
            Descartar(eventData);
            return ValueTask.FromResult(result);
        }

        public override DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
        {
            Descartar(eventData);
            return result;
        }

        public override Task TransactionRolledBackAsync(
            DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            Descartar(eventData);
            return Task.CompletedTask;
        }

        public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData)
            => Descartar(eventData);

        public override Task TransactionFailedAsync(
            DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken = default)
        {
            Descartar(eventData);
            return Task.CompletedTask;
        }

        public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData)
            => Descartar(eventData);

        private static void Descartar(DbContextEventData eventData)
        {
            if (eventData.Context is AppDbContext db) db.DescartarHistorialPendiente();
        }
    }
}
