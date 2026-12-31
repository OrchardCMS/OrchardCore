# Integrate Facebook social plugins

In order to integrate Social plugins from Facebook, you must enable and configure The `OrchardCore.Facebook.Widgets` module. You can learn more about [here](../../reference/modules/Facebook/README.md)

## What you will build

You will build a Blog and give the ability to your readers to share quotes using the [Quote Plugin](https://developers.facebook.com/docs/plugins/quote).

## What you will need

Follow the guide to [create a new Orchard Core CMS website](../../guides/create-cms-application/README.md)

## Login to admin and enable Facebook social plugins widgets feature

Navigate to <https://localhost:5001/admin> and enable the Facebook Social Plugins Widgets.

![The Features page filtered on Meta, with the Meta Social Plugins Widgets feature enabled.](images/meta-widgets-feature.webp)

Create a new application at <https://developers.facebook.com/apps/> and copy the appid and app secret to <https://localhost:5001/Admin/Settings/OrchardCore.Facebook>

![The Meta App settings, with the Application Identifier and Secret Key fields.](images/meta-app-settings.webp)

## Add the Facebook quote widget to footer layer

Navigate to <https://localhost:5001/OrchardCore.Layers/Admin/Index>. At the Footer Zone Press Add widget and Select `Facebook Quote` from the list.

![The Widgets and Layers page, with the Add widget menu of the Footer zone open.](images/add-meta-widget.webp)

Give a title and publish the widget.

![The editor of a new Facebook Quote widget, titled FB Quote, in the Always layer.](images/meta-quote-widget.webp)

## Check the result

Navigate to a blog post eg. <https://localhost:5001/blog/post-1> and select the title. Now you can share is as a Quote.

![A blog post with its title selected and a Share Quote button of Facebook above the selection](assets/share-post-1-title.jpg)

## Summary

You just integrated the "Facebook Quote" Social Plugin to your Blog!
