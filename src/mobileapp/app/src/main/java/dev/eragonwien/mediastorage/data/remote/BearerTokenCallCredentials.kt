package dev.eragonwien.mediastorage.data.remote

import io.grpc.CallCredentials
import io.grpc.Metadata
import io.grpc.Status
import kotlinx.coroutines.runBlocking
import java.util.concurrent.Executor

/**
 * Standard gRPC CallCredentials provider injecting the default HTTP Authorization header
 * ("Authorization: Bearer <token>") expected and parsed by ASP.NET Core Bearer authentication.
 */
class BearerTokenCallCredentials(
    private val tokenProvider: suspend () -> String?
) : CallCredentials() {

    companion object {
        val AUTHORIZATION_METADATA_KEY: Metadata.Key<String> = Metadata.Key.of(
            "Authorization",
            Metadata.ASCII_STRING_MARSHALLER
        )
    }

    override fun applyRequestMetadata(
        requestInfo: RequestInfo,
        executor: Executor,
        applier: MetadataApplier
    ) {
        executor.execute {
            try {
                val token = runBlocking { tokenProvider() }
                if (token.isNullOrBlank()) {
                    applier.fail(Status.UNAUTHENTICATED.withDescription("Active Google ID Bearer Token is missing or expired."))
                    return@execute
                }

                val headers = Metadata()
                headers.put(AUTHORIZATION_METADATA_KEY, "Bearer $token")
                applier.apply(headers)
            } catch (e: Throwable) {
                applier.fail(Status.UNAUTHENTICATED.withCause(e).withDescription("Failed to retrieve Bearer token: ${e.message}"))
            }
        }
    }

    override fun thisUsesUnstableApi() {
        // Required method by gRPC CallCredentials abstract class
    }
}
