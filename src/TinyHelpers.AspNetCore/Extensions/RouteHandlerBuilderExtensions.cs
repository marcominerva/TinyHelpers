using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using System.Net.Mime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

#if NET9_0_OR_GREATER
using Microsoft.OpenApi;
#endif

namespace TinyHelpers.AspNetCore.Extensions;

/// <summary>
/// Adds endpoint metadata helpers for <see cref="IEndpointConventionBuilder" /> implementations, including <see cref="RouteHandlerBuilder" />.
/// </summary>
/// <remarks>
/// Keeping request and response metadata next to the route mapping makes minimal APIs easier to review and helps the
/// generated OpenAPI document remain synchronized with the endpoint behavior.
/// </remarks>
/// <seealso cref="RouteHandlerBuilder"/>
public static class RouteHandlerBuilderExtensions
{
    /// <summary>
    /// Declares a set of <see cref="ProblemDetails" /> responses on the endpoint for expected failure status codes.
    /// </summary>
    /// <param name="builder">The route configuration being extended.</param>
    /// <param name="statusCodes">The HTTP status codes that should be described as <see cref="ProblemDetails" /> responses.</param>
    /// <returns>The same <see cref="RouteHandlerBuilder" /> so calls can be chained.</returns>
    /// <remarks>
    /// Use this helper when an endpoint can fail with several documented status codes and all of them share the same
    /// problem-details payload shape.
    /// </remarks>
    public static RouteHandlerBuilder ProducesDefaultProblem(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.ProducesProblem(statusCode);
        }

        return builder;
    }

    extension<TBuilder>(TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
#if NET10_0_OR_GREATER
        /// <summary>
        /// Updates the OpenAPI description for a specific response code when the default generated text is too generic.
        /// </summary>
        /// <param name="statusCode">The HTTP status code to annotate.</param>
        /// <param name="description">The text to show in the generated OpenAPI document.</param>
        /// <returns>The same <typeparamref name="TBuilder"/> so additional configuration can continue fluently.</returns>
        public TBuilder WithResponseDescription(int statusCode, string description)
        {
            builder.AddOpenApiOperationTransformer((operation, _, _) =>
            {
                if (operation.Responses?.TryGetValue(statusCode.ToString(), out var response) == true)
                {
                    response.Description = description;
                }

                return Task.CompletedTask;
            });

            return builder;
        }

        /// <summary>
        /// Adds a required <c>Location</c> header to creation responses so consumers know where to find the created resource.
        /// </summary>
        /// <param name="description">The OpenAPI description for the <c>Location</c> header.</param>
        /// <param name="statusCode">The status code whose response should advertise the header.</param>
        /// <returns>The same <typeparamref name="TBuilder"/> so additional configuration can continue fluently.</returns>
        public TBuilder WithLocationHeader(string description = "Location of the created resource", int statusCode = StatusCodes.Status201Created)
        {
            builder.AddOpenApiOperationTransformer((operation, _, _) =>
            {
                if (operation.Responses?.TryGetValue(statusCode.ToString(), out var response) == true)
                {
                    if (response is OpenApiResponse openApiResponse && openApiResponse.Headers == null)
                    {
                        openApiResponse.Headers = new Dictionary<string, IOpenApiHeader>();
                    }

                    response.Headers?["Location"] = new OpenApiHeader
                    {
                        Description = description,
                        Required = true,
                        Schema = new OpenApiSchema
                        {
                            Type = JsonSchemaType.String,
                            Format = "uri"
                        }
                    };
                }

                return Task.CompletedTask;
            });

            return builder;
        }

        /// <summary>
        /// Parses a JSON string and uses it as an example for the endpoint's <c>application/json</c> request body in OpenAPI.
        /// </summary>
        /// <param name="example">The example payload as valid JSON text.</param>
        /// <returns>The same <typeparamref name="TBuilder" /> so calls can be chained.</returns>
        /// <exception cref="JsonException"><paramref name="example" /> is not valid JSON.</exception>
        /// <remarks>
        /// The example is applied only if the generated OpenAPI operation already describes an <c>application/json</c>
        /// request body. It does not change how the endpoint handles requests.
        /// </remarks>
        public TBuilder WithExample([StringSyntax(StringSyntaxAttribute.Json)] string example)
            => builder.WithExample(JsonNode.Parse(example));

        /// <summary>
        /// Uses a <see cref="JsonNode" /> as an example for the endpoint's <c>application/json</c> request body in OpenAPI.
        /// </summary>
        /// <param name="example">The example payload, or <see langword="null" /> to clear the example.</param>
        /// <returns>The same <typeparamref name="TBuilder" /> so calls can be chained.</returns>
        /// <remarks>
        /// The example is applied only if the generated OpenAPI operation already describes an <c>application/json</c>
        /// request body. It does not change how the endpoint handles requests.
        /// </remarks>
        public TBuilder WithExample(JsonNode? example)
        {
            builder.AddOpenApiOperationTransformer((operation, _, _) =>
            {
                if (operation.RequestBody?.Content?.TryGetValue(MediaTypeNames.Application.Json, out var mediaType) == true && mediaType is OpenApiMediaType content)
                {
                    content.Example = example;
                }

                return Task.CompletedTask;
            });

            return builder;
        }
#endif
    }
}
