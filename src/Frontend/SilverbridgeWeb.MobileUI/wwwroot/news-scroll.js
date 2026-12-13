window.mobileNewsScroll = {
    getPosition: () => window.scrollY,
    restore: (position) => window.scrollTo(0, position)
};
