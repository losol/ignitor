/*
 * Copyright (c) 2026, Incendi <info@incendi.no>
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Ignis.Api.Conventions;

/// <summary>Removes the endpoints marked with <see cref="RequiresFhirStoreAttribute"/>.</summary>
public sealed class RemoveFhirStoreEndpointsConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers.ToList())
        {
            if (RequiresFhirStore(controller))
            {
                application.Controllers.Remove(controller);
                continue;
            }

            foreach (var action in controller.Actions.Where(RequiresFhirStore).ToList())
                controller.Actions.Remove(action);
        }
    }

    private static bool RequiresFhirStore(ICommonModel model) =>
        model.Attributes.OfType<RequiresFhirStoreAttribute>().Any();
}
